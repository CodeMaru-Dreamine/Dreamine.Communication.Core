using Dreamine.Communication.Abstractions.Enums;
using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;
using Dreamine.Communication.Abstractions.Options;
using Dreamine.Communication.Core.Queues;

namespace Dreamine.Communication.Core.Resilience;

/// <summary>
/// \if KO
/// <para>내부 메시지 전송 계층에 자동 재연결, 지수 백오프 및 연결 끊김 송신 큐를 추가합니다.</para>
/// \endif
/// \if EN
/// <para>Adds automatic reconnection, exponential backoff, and disconnected-send queueing to an inner message transport.</para>
/// \endif
/// </summary>
public sealed class ResilientMessageTransport : IMessageTransport
{
    /// <summary>
    /// \if KO
    /// <para>inner Transport 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the inner transport value.</para>
    /// \endif
    /// </summary>
    private readonly IMessageTransport _innerTransport;
    /// <summary>
    /// \if KO
    /// <para>reconnect Policy 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the reconnect policy value.</para>
    /// \endif
    /// </summary>
    private readonly ReconnectPolicy _reconnectPolicy;
    /// <summary>
    /// \if KO
    /// <para>queue Options 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the queue options value.</para>
    /// \endif
    /// </summary>
    private readonly OutboundQueueOptions _queueOptions;
    /// <summary>
    /// \if KO
    /// <para>outbound Queue 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the outbound queue value.</para>
    /// \endif
    /// </summary>
    private readonly IOutboundMessageQueue _outboundQueue;
    /// <summary>
    /// \if KO
    /// <para>delay Calculator 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the delay calculator value.</para>
    /// \endif
    /// </summary>
    private readonly ReconnectDelayCalculator _delayCalculator;
    /// <summary>
    /// \if KO
    /// <para>flush Lock 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the flush lock value.</para>
    /// \endif
    /// </summary>
    private readonly SemaphoreSlim _flushLock = new(1, 1);
    /// <summary>
    /// \if KO
    /// <para>loop Sync 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the loop sync value.</para>
    /// \endif
    /// </summary>
    private readonly object _loopSync = new();
    /// <summary>
    /// \if KO
    /// <para>notify Sync 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the notify sync value.</para>
    /// \endif
    /// </summary>
    private readonly object _notifySync = new();

    /// <summary>
    /// \if KO
    /// <para>lifetime Cts 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the lifetime cts value.</para>
    /// \endif
    /// </summary>
    private CancellationTokenSource _lifetimeCts = new();
    /// <summary>
    /// \if KO
    /// <para>resilience Loop Task 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the resilience loop task value.</para>
    /// \endif
    /// </summary>
    private Task? _resilienceLoopTask;
    /// <summary>
    /// \if KO
    /// <para>manual Disconnect Requested 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the manual disconnect requested value.</para>
    /// \endif
    /// </summary>
    private int _manualDisconnectRequested = 1;
    /// <summary>
    /// \if KO
    /// <para>resilience Loop Requested 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the resilience loop requested value.</para>
    /// \endif
    /// </summary>
    private int _resilienceLoopRequested;
    /// <summary>
    /// \if KO
    /// <para>dispose Guard 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the dispose guard value.</para>
    /// \endif
    /// </summary>
    private int _disposeGuard;   // Interlocked: 0 = live, 1 = disposed
    /// <summary>
    /// \if KO
    /// <para>disposed 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the disposed value.</para>
    /// \endif
    /// </summary>
    private bool _disposed;
    /// <summary>
    /// \if KO
    /// <para>last Notified State 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the last notified state value.</para>
    /// \endif
    /// </summary>
    private ConnectionState _lastNotifiedState = ConnectionState.Disconnected;

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층과 선택적 복원·큐 설정으로 전송 계층을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the transport with an inner transport and optional resilience and queue settings.</para>
    /// \endif
    /// </summary>
    /// <param name="innerTransport">
    /// \if KO
    /// <para>실제 연결과 송수신을 담당할 전송 계층입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The transport responsible for the physical connection and message transfer.</para>
    /// \endif
    /// </param>
    /// <param name="reconnectPolicy">
    /// \if KO
    /// <para>재연결 간격과 횟수를 제어할 정책입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The policy controlling reconnection intervals and attempts.</para>
    /// \endif
    /// </param>
    /// <param name="queueOptions">
    /// \if KO
    /// <para>연결 끊김 송신 처리와 큐 제한 설정입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The disconnected-send behavior and queue limits.</para>
    /// \endif
    /// </param>
    /// <param name="outboundQueue">
    /// \if KO
    /// <para>사용자 지정 송신 큐이며, <see langword="null"/>이면 메모리 큐를 생성합니다.</para>
    /// \endif
    /// \if EN
    /// <para>A custom outbound queue; <see langword="null"/> creates an in-memory queue.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="innerTransport"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="innerTransport"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public ResilientMessageTransport(
        IMessageTransport innerTransport,
        ReconnectPolicy? reconnectPolicy = null,
        OutboundQueueOptions? queueOptions = null,
        IOutboundMessageQueue? outboundQueue = null)
    {
        _innerTransport = innerTransport ?? throw new ArgumentNullException(nameof(innerTransport));
        _reconnectPolicy = reconnectPolicy ?? new ReconnectPolicy();
        _queueOptions = queueOptions ?? new OutboundQueueOptions();
        _outboundQueue = outboundQueue ?? new InMemoryOutboundMessageQueue(_queueOptions);
        _delayCalculator = new ReconnectDelayCalculator(_reconnectPolicy);

        _lastNotifiedState = State;
        _innerTransport.MessageReceived += OnInnerMessageReceived;
    }

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층이 메시지를 수신했을 때 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Occurs when the inner transport receives a message.</para>
    /// \endif
    /// </summary>
    public event EventHandler<MessageEnvelope>? MessageReceived;

    /// <summary>
    /// \if KO
    /// <para>복원 동작을 반영한 유효 연결 상태가 변경될 때 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Occurs when the effective connection state, including resilience activity, changes.</para>
    /// \endif
    /// </summary>
    public event EventHandler<ConnectionState>? StateChanged;

    /// <summary>
    /// \if KO
    /// <para>송신 대기 큐의 메시지 수가 변경될 때 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Occurs when the number of queued outbound messages changes.</para>
    /// \endif
    /// </summary>
    public event EventHandler<int>? QueueCountChanged;

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층의 전송 방식을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the transport kind of the inner transport.</para>
    /// \endif
    /// </summary>
    public TransportKind Kind => _innerTransport.Kind;

    /// <summary>
    /// \if KO
    /// <para>내부 상태와 재연결 루프를 반영한 현재 유효 연결 상태를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the effective connection state derived from the inner state and reconnection loop.</para>
    /// \endif
    /// </summary>
    public ConnectionState State
    {
        get
        {
            if (IsOperationalState(_innerTransport.State))
            {
                return _innerTransport.State;
            }

            if (_reconnectPolicy.Enabled &&
                !IsManualDisconnectRequested &&
                IsResilienceLoopRequested)
            {
                return ConnectionState.Connecting;
            }

            return _innerTransport.State;
        }
    }

    /// <summary>
    /// \if KO
    /// <para>현재 송신 대기 큐에 저장된 메시지 수를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the number of messages currently waiting in the outbound queue.</para>
    /// \endif
    /// </summary>
    public int QueuedMessageCount => _outboundQueue.Count;

    /// <summary>
    /// \if KO
    /// <para>내부 연결과 필요 시 백그라운드 재연결 루프를 시작합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Starts the inner connection and, when enabled, the background reconnection loop.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>최초 연결과 큐 전송 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe cancellation of the initial connection and queue flush.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 연결 및 초기 큐 처리 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing connection and initial queue processing.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ObjectDisposedException">
    /// \if KO
    /// <para>이미 해제된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the transport has been disposed.</para>
    /// \endif
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        SetManualDisconnectRequested(false);
        EnsureResilienceLoopStarted();
        NotifyStateChangedIfNeeded();

        try
        {
            await _innerTransport.ConnectAsync(cancellationToken).ConfigureAwait(false);
            NotifyStateChangedIfNeeded();

            if (_queueOptions.FlushOnReconnect)
            {
                await FlushQueueAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        catch
        {
            NotifyStateChangedIfNeeded();

            if (!_reconnectPolicy.Enabled)
            {
                throw;
            }

            // 자동 재접속 모드에서는 최초 연결 실패를 치명 오류로 보지 않습니다.
            // 이후 백그라운드 재접속 루프가 계속 연결을 시도합니다.
        }
    }

    /// <summary>
    /// \if KO
    /// <para>자동 재연결을 중지하고 내부 연결을 종료합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stops automatic reconnection and disconnects the inner transport.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>연결 해제 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe disconnection cancellation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 연결 해제 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing asynchronous disconnection.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ObjectDisposedException">
    /// \if KO
    /// <para>이미 해제된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the transport has been disposed.</para>
    /// \endif
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        SetManualDisconnectRequested(true);
        SetResilienceLoopRequested(false);
        NotifyStateChangedIfNeeded();

        await _innerTransport.DisconnectAsync(cancellationToken).ConfigureAwait(false);
        NotifyStateChangedIfNeeded();
    }

    /// <summary>
    /// \if KO
    /// <para>연결 상태와 끊김 송신 정책에 따라 즉시 전송하거나 큐에 저장합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Sends immediately or queues the message according to connection state and policy.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>전송할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to send.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>송신 또는 큐 저장 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe cancellation of sending or queueing.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 송신 또는 큐 저장 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing asynchronous sending or queueing.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="message"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="message"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// \if KO
    /// <para>연결 끊김 정책이 즉시 실패이거나 지원하지 않는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when disconnected-send policy requires failure or is unsupported.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// \if KO
    /// <para>이미 해제된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the transport has been disposed.</para>
    /// \endif
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    public async Task SendAsync(
        MessageEnvelope message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ThrowIfDisposed();

        SetManualDisconnectRequested(false);

        if (IsOperationalState(_innerTransport.State))
        {
            try
            {
                await _innerTransport.SendAsync(message, cancellationToken).ConfigureAwait(false);
                NotifyStateChangedIfNeeded();
                return;
            }
            catch
            {
                await HandleDisconnectedSendAsync(message, cancellationToken).ConfigureAwait(false);
                EnsureResilienceLoopStarted();
                NotifyStateChangedIfNeeded();
                return;
            }
        }

        await HandleDisconnectedSendAsync(message, cancellationToken).ConfigureAwait(false);
        EnsureResilienceLoopStarted();
        NotifyStateChangedIfNeeded();
    }

    /// <summary>
    /// \if KO
    /// <para>연결된 동안 만료되지 않은 송신 대기 메시지를 순서대로 전송합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Sends non-expired queued messages in order while connected.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>큐 전송 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe queue-flush cancellation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 큐 전송 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing the asynchronous queue flush.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ObjectDisposedException">
    /// \if KO
    /// <para>이미 해제된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the transport has been disposed.</para>
    /// \endif
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    public async Task FlushQueueAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        if (!_queueOptions.FlushOnReconnect)
        {
            return;
        }

        await _flushLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            while (IsOperationalState(_innerTransport.State))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var queuedMessage = await _outboundQueue
                    .TryDequeueAsync(cancellationToken)
                    .ConfigureAwait(false);

                if (queuedMessage is null)
                {
                    NotifyQueueCountChanged();
                    NotifyStateChangedIfNeeded();
                    return;
                }

                NotifyQueueCountChanged();

                if (queuedMessage.IsExpired(
                        _queueOptions.MaxMessageAge,
                        DateTimeOffset.UtcNow))
                {
                    continue;
                }

                try
                {
                    await _innerTransport
                        .SendAsync(queuedMessage.Message, cancellationToken)
                        .ConfigureAwait(false);

                    NotifyQueueCountChanged();
                    NotifyStateChangedIfNeeded();
                }
                catch (Exception ex)
                {
                    await _outboundQueue
                        .EnqueueFrontAsync(queuedMessage.WithFailure(ex), cancellationToken)
                        .ConfigureAwait(false);

                    NotifyQueueCountChanged();
                    EnsureResilienceLoopStarted();
                    NotifyStateChangedIfNeeded();
                    return;
                }
            }
        }
        finally
        {
            _flushLock.Release();
        }
    }

    /// <summary>
    /// \if KO
    /// <para>재연결 루프를 중지하고 내부 전송 계층과 동기화 리소스를 비동기 해제합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stops the reconnection loop and asynchronously releases the inner transport and synchronization resources.</para>
    /// \endif
    /// <returns>
    /// \if KO
    /// <para>비동기 리소스 해제 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A value task representing asynchronous resource disposal.</para>
    /// \endif
    /// </returns>
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        // Interlocked guard prevents concurrent double-dispose.
        if (Interlocked.CompareExchange(ref _disposeGuard, 1, 0) != 0)
        {
            return;
        }

        _disposed = true;
        SetManualDisconnectRequested(true);
        SetResilienceLoopRequested(false);

        _innerTransport.MessageReceived -= OnInnerMessageReceived;

        try
        {
            await _lifetimeCts.CancelAsync().ConfigureAwait(false);
        }
        catch
        {
            // Dispose 경로에서는 취소 실패를 무시합니다.
        }

        if (_resilienceLoopTask is not null)
        {
            try
            {
                await _resilienceLoopTask.ConfigureAwait(false);
            }
            catch
            {
                // Dispose 경로에서는 백그라운드 루프 예외를 무시합니다.
            }
        }

        _lifetimeCts.Dispose();
        _flushLock.Dispose();

        await _innerTransport.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// \if KO
    /// <para>연결 끊김 송신 정책에 따라 실패, 큐 저장 또는 연결 대기 후 송신을 수행합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Applies the disconnected-send policy by failing, queueing, or waiting to send.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>처리할 송신 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The outbound message to process.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>비동기 처리 취소 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to cancel asynchronous processing.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>정책 처리 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing policy processing.</para>
    /// \endif
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// \if KO
    /// <para>정책이 즉시 실패이거나 알 수 없는 값인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown for the fail policy or an unknown policy value.</para>
    /// \endif
    /// </exception>
    private async Task HandleDisconnectedSendAsync(
        MessageEnvelope message,
        CancellationToken cancellationToken)
    {
        switch (_queueOptions.DisconnectedSendPolicy)
        {
            case DisconnectedSendPolicy.Fail:
                throw new InvalidOperationException("Transport is not connected.");

            case DisconnectedSendPolicy.Queue:
                await _outboundQueue
                    .EnqueueAsync(new QueuedOutboundMessage(message), cancellationToken)
                    .ConfigureAwait(false);

                NotifyQueueCountChanged();
                return;

            case DisconnectedSendPolicy.WaitUntilConnected:
                await WaitUntilConnectedAsync(cancellationToken).ConfigureAwait(false);
                await _innerTransport.SendAsync(message, cancellationToken).ConfigureAwait(false);
                NotifyStateChangedIfNeeded();
                return;

            default:
                throw new InvalidOperationException(
                    $"Unsupported disconnected send policy: {_queueOptions.DisconnectedSendPolicy}");
        }
    }

    /// <summary>
    /// \if KO
    /// <para>복원 루프를 시작하고 내부 전송 계층이 연결될 때까지 비동기 대기합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Starts the resilience loop and asynchronously waits for the inner transport to connect.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>대기 취소 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to cancel waiting.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>연결 대기 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing the connection wait.</para>
    /// \endif
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>취소가 요청된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    private async Task WaitUntilConnectedAsync(CancellationToken cancellationToken)
    {
        EnsureResilienceLoopStarted();
        NotifyStateChangedIfNeeded();

        while (!IsOperationalState(_innerTransport.State))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(_reconnectPolicy.WatchInterval, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    /// <summary>
    /// \if KO
    /// <para>자동 재연결이 활성화된 경우 복원 루프가 하나만 실행되도록 보장합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Ensures that exactly one resilience loop runs when automatic reconnection is enabled.</para>
    /// \endif
    /// </summary>
    private void EnsureResilienceLoopStarted()
    {
        if (!_reconnectPolicy.Enabled)
        {
            return;
        }

        lock (_loopSync)
        {
            if (_disposed)
            {
                return;
            }

            SetResilienceLoopRequested(true);

            if (_resilienceLoopTask is { IsCompleted: false })
            {
                return;
            }

            if (_lifetimeCts.IsCancellationRequested)
            {
                _lifetimeCts.Dispose();
                _lifetimeCts = new CancellationTokenSource();
            }

            _resilienceLoopTask = Task.Run(
                () => RunResilienceLoopAsync(_lifetimeCts.Token),
                CancellationToken.None);
        }
    }

    /// <summary>
    /// \if KO
    /// <para>연결 감시, 재연결 백오프 및 큐 전송을 수행하는 백그라운드 루프를 실행합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Runs the background loop for connection monitoring, reconnection backoff, and queue flushing.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>루프 종료를 요청하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to request loop termination.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>복원 루프 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing the resilience loop.</para>
    /// \endif
    /// </returns>
    private async Task RunResilienceLoopAsync(CancellationToken cancellationToken)
    {
        var reconnectAttempt = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            NotifyStateChangedIfNeeded();

            if (IsManualDisconnectRequested)
            {
                await DelaySafelyAsync(
                    _reconnectPolicy.WatchInterval,
                    cancellationToken)
                    .ConfigureAwait(false);

                continue;
            }

            if (IsOperationalState(_innerTransport.State))
            {
                reconnectAttempt = 0;
                NotifyStateChangedIfNeeded();

                if (_queueOptions.FlushOnReconnect && _outboundQueue.Count > 0)
                {
                    await FlushQueueAsync(cancellationToken).ConfigureAwait(false);
                }

                await DelaySafelyAsync(
                    _reconnectPolicy.WatchInterval,
                    cancellationToken)
                    .ConfigureAwait(false);

                continue;
            }

            if (_innerTransport.State == ConnectionState.Disconnecting)
            {
                await DelaySafelyAsync(
                    _reconnectPolicy.WatchInterval,
                    cancellationToken)
                    .ConfigureAwait(false);

                continue;
            }

            if (_reconnectPolicy.MaxRetryCount is not null &&
                reconnectAttempt >= _reconnectPolicy.MaxRetryCount.Value)
            {
                await DelaySafelyAsync(
                    _reconnectPolicy.MaxDelay,
                    cancellationToken)
                    .ConfigureAwait(false);

                continue;
            }

            reconnectAttempt++;
            NotifyStateChangedIfNeeded();

            try
            {
                await _innerTransport.ConnectAsync(cancellationToken).ConfigureAwait(false);
                reconnectAttempt = 0;
                NotifyStateChangedIfNeeded();

                if (_queueOptions.FlushOnReconnect)
                {
                    await FlushQueueAsync(cancellationToken).ConfigureAwait(false);
                }
            }
            catch
            {
                NotifyStateChangedIfNeeded();

                var delay = _delayCalculator.Calculate(reconnectAttempt);

                await DelaySafelyAsync(delay, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 상태가 메시지 송신 가능한 연결 또는 수신 대기 상태인지 확인합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Determines whether a state is connected or listening and therefore operational.</para>
    /// \endif
    /// </summary>
    /// <param name="state">
    /// \if KO
    /// <para>검사할 연결 상태입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The connection state to inspect.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>동작 가능한 상태이면 <see langword="true"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para><see langword="true"/> when the state is operational.</para>
    /// \endif
    /// </returns>
    private static bool IsOperationalState(ConnectionState state)
    {
        return state is ConnectionState.Connected or ConnectionState.Listening;
    }

    /// <summary>
    /// \if KO
    /// <para>호출자가 수동 연결 해제를 요청했는지 스레드 안전하게 확인합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets, in a thread-safe manner, whether the caller requested manual disconnection.</para>
    /// \endif
    /// </summary>
    private bool IsManualDisconnectRequested =>
        Volatile.Read(ref _manualDisconnectRequested) != 0;

    /// <summary>
    /// \if KO
    /// <para>연결 복원 루프 실행이 요청되었는지 스레드 안전하게 확인합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets, in a thread-safe manner, whether execution of the connection-resilience loop was requested.</para>
    /// \endif
    /// </summary>
    private bool IsResilienceLoopRequested =>
        Volatile.Read(ref _resilienceLoopRequested) != 0;

    /// <summary>
    /// \if KO
    /// <para>수동 연결 해제 요청 플래그를 스레드 안전하게 설정합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Sets the manual-disconnection flag in a thread-safe manner.</para>
    /// \endif
    /// </summary>
    /// <param name="value">
    /// \if KO
    /// <para>설정할 플래그 값입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The flag value to set.</para>
    /// \endif
    /// </param>
    private void SetManualDisconnectRequested(bool value)
    {
        Interlocked.Exchange(ref _manualDisconnectRequested, value ? 1 : 0);
    }

    /// <summary>
    /// \if KO
    /// <para>복원 루프 실행 요청 플래그를 스레드 안전하게 설정합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Sets the resilience-loop request flag in a thread-safe manner.</para>
    /// \endif
    /// </summary>
    /// <param name="value">
    /// \if KO
    /// <para>설정할 플래그 값입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The flag value to set.</para>
    /// \endif
    /// </param>
    private void SetResilienceLoopRequested(bool value)
    {
        Interlocked.Exchange(ref _resilienceLoopRequested, value ? 1 : 0);
    }

    /// <summary>
    /// \if KO
    /// <para>최소 양수 시간 동안 대기하고 정상적인 취소 예외를 내부에서 처리합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Delays for a positive duration and handles normal cancellation internally.</para>
    /// \endif
    /// </summary>
    /// <param name="delay">
    /// \if KO
    /// <para>대기할 시간입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The duration to wait.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>대기 취소 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to cancel the delay.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>안전한 비동기 대기 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing the safe asynchronous delay.</para>
    /// \endif
    /// </returns>
    private static async Task DelaySafelyAsync(
        TimeSpan delay,
        CancellationToken cancellationToken)
    {
        if (delay <= TimeSpan.Zero)
        {
            delay = TimeSpan.FromMilliseconds(1);
        }

        try
        {
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // 정상적인 종료 경로입니다.
        }
    }

    /// <summary>
    /// \if KO
    /// <para>내부 수신 이벤트를 현재 전송 계층의 수신 이벤트로 다시 발생시킵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Re-raises an inner receive event through this transport.</para>
    /// \endif
    /// </summary>
    /// <param name="sender">
    /// \if KO
    /// <para>내부 이벤트 발생 객체이며 사용하지 않습니다.</para>
    /// \endif
    /// \if EN
    /// <para>The inner event sender; it is not used.</para>
    /// \endif
    /// </param>
    /// <param name="message">
    /// \if KO
    /// <para>수신한 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The received message.</para>
    /// \endif
    /// </param>
    private void OnInnerMessageReceived(object? sender, MessageEnvelope message)
    {
        MessageReceived?.Invoke(this, message);
    }

    /// <summary>
    /// \if KO
    /// <para>마지막 알림 이후 유효 연결 상태가 바뀐 경우에만 상태 변경 이벤트를 발생시킵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Raises the state-change event only when the effective state changed since the last notification.</para>
    /// \endif
    /// </summary>
    private void NotifyStateChangedIfNeeded()
    {
        var currentState = State;
        EventHandler<ConnectionState>? handler;

        lock (_notifySync)
        {
            if (_lastNotifiedState == currentState)
            {
                return;
            }

            _lastNotifiedState = currentState;
            handler = StateChanged;
        }

        handler?.Invoke(this, currentState);
    }

    /// <summary>
    /// \if KO
    /// <para>현재 송신 큐 개수로 큐 변경 이벤트를 발생시킵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Raises the queue-count event with the current outbound queue size.</para>
    /// \endif
    /// </summary>
    private void NotifyQueueCountChanged()
    {
        QueueCountChanged?.Invoke(this, _outboundQueue.Count);
    }

    /// <summary>
    /// \if KO
    /// <para>전송 계층이 이미 해제되었으면 예외를 발생시킵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Throws when the transport has already been disposed.</para>
    /// \endif
    /// </summary>
    /// <exception cref="ObjectDisposedException">
    /// \if KO
    /// <para>인스턴스가 해제된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the instance has been disposed.</para>
    /// \endif
    /// </exception>
    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
