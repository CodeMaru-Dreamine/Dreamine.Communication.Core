using System.Runtime.CompilerServices;
using System.Text;

namespace Dreamine.Communication.Core.Framing;

/// <summary>
/// \if KO
/// <para>지정한 바이트 구분자로 스트림의 메시지 경계를 구분합니다.</para>
/// \endif
/// \if EN
/// <para>Delimits message boundaries in a stream using a configured byte delimiter.</para>
/// \endif
/// </summary>
public sealed class DelimiterMessageFrameCodec : IMessageFrameCodec
{
    /// <summary>
    /// \if KO
    /// <para>delimiter 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the delimiter value.</para>
    /// \endif
    /// </summary>
    private readonly byte[] _delimiter;
    /// <summary>
    /// \if KO
    /// <para>max Frame Length 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the max frame length value.</para>
    /// \endif
    /// </summary>
    private readonly int _maxFrameLength;
    /// <summary>
    /// \if KO
    /// <para>read Buffers 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the read buffers value.</para>
    /// \endif
    /// </summary>
    private readonly ConditionalWeakTable<Stream, FrameReadBuffer> _readBuffers = new();

    /// <summary>
    /// \if KO
    /// <para>CRLF, UTF-8 및 1MiB 제한을 사용하는 코덱을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes a codec using CRLF, UTF-8, and a 1 MiB limit.</para>
    /// \endif
    /// </summary>
    public DelimiterMessageFrameCodec()
        : this("\r\n", Encoding.UTF8, 1024 * 1024)
    {
    }

    /// <summary>
    /// \if KO
    /// <para>구분자, 인코딩 및 최대 프레임 길이를 지정하여 코덱을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the codec with a delimiter, encoding, and maximum frame length.</para>
    /// \endif
    /// </summary>
    /// <param name="delimiter">
    /// \if KO
    /// <para>메시지 끝을 표시할 문자열입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The string that marks the end of a message.</para>
    /// \endif
    /// </param>
    /// <param name="encoding">
    /// \if KO
    /// <para>구분자를 바이트로 변환할 인코딩입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The encoding used to convert the delimiter to bytes.</para>
    /// \endif
    /// </param>
    /// <param name="maxFrameLength">
    /// \if KO
    /// <para>구분자를 제외한 최대 프레임 바이트 수입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The maximum frame size in bytes, excluding the delimiter.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para><paramref name="delimiter"/>가 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="delimiter"/> is empty.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="encoding"/>이 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="encoding"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// \if KO
    /// <para><paramref name="maxFrameLength"/>가 0 이하인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="maxFrameLength"/> is zero or negative.</para>
    /// \endif
    /// </exception>
    public DelimiterMessageFrameCodec(
        string delimiter,
        Encoding encoding,
        int maxFrameLength)
    {
        ArgumentException.ThrowIfNullOrEmpty(delimiter);
        ArgumentNullException.ThrowIfNull(encoding);

        if (maxFrameLength <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxFrameLength));
        }

        _delimiter = encoding.GetBytes(delimiter);
        _maxFrameLength = maxFrameLength;
    }

    /// <summary>
    /// \if KO
    /// <para>페이로드와 구분자를 차례로 스트림에 비동기 기록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously writes the payload followed by the delimiter.</para>
    /// \endif
    /// </summary>
    /// <param name="stream">
    /// \if KO
    /// <para>기록할 스트림입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The destination stream.</para>
    /// \endif
    /// </param>
    /// <param name="payload">
    /// \if KO
    /// <para>구분자 앞에 기록할 메시지 데이터입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message data written before the delimiter.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>쓰기 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe write cancellation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 프레임 쓰기 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing the asynchronous frame write.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para>스트림 또는 페이로드가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the stream or payload is <see langword="null"/>.</para>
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
    public async Task WriteFrameAsync(
        Stream stream,
        byte[] payload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(payload);

        await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
        await stream.WriteAsync(_delimiter, cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// \if KO
    /// <para>구분자까지의 바이트를 하나의 프레임으로 비동기 읽습니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously reads bytes through the next delimiter as one frame.</para>
    /// \endif
    /// </summary>
    /// <param name="stream">
    /// \if KO
    /// <para>읽을 스트림입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The source stream.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>읽기 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe read cancellation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>구분자를 제외한 프레임이며, 데이터 없이 스트림이 끝나면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The frame without its delimiter, or <see langword="null"/> when the stream ends without data.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="stream"/>이 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="stream"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="InvalidDataException">
    /// \if KO
    /// <para>프레임이 최대 길이를 초과한 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when a frame exceeds the maximum length.</para>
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
    public async Task<byte[]?> ReadFrameAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var frame = new List<byte>(Math.Min(_maxFrameLength, 4096));
        var temp = new byte[Math.Min(_maxFrameLength, 4096)];
        var readBuffer = _readBuffers.GetValue(stream, _ => new FrameReadBuffer());

        while (true)
        {
            if (TryConsumeBufferedBytes(readBuffer, frame, out var frameBytes))
            {
                return frameBytes;
            }

            var read = await stream.ReadAsync(
                    temp.AsMemory(0, temp.Length),
                    cancellationToken)
                .ConfigureAwait(false);

            if (read == 0)
            {
                return frame.Count == 0
                    ? null
                    : frame.ToArray();
            }

            lock (readBuffer.SyncRoot)
            {
                for (var index = 0; index < read; index++)
                {
                    readBuffer.Pending.Enqueue(temp[index]);
                }
            }
        }
    }

    /// <summary>
    /// \if KO
    /// <para>스트림별 대기 버퍼의 바이트를 소비해 완전한 구분자 프레임 생성을 시도합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Consumes bytes from a per-stream pending buffer and attempts to produce a complete delimited frame.</para>
    /// \endif
    /// </summary>
    /// <param name="readBuffer">
    /// \if KO
    /// <para>아직 처리하지 않은 바이트가 저장된 버퍼입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The buffer containing bytes not yet processed.</para>
    /// \endif
    /// </param>
    /// <param name="frame">
    /// \if KO
    /// <para>현재 조립 중인 프레임 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The frame bytes currently being assembled.</para>
    /// \endif
    /// </param>
    /// <param name="result">
    /// \if KO
    /// <para>완성된 경우 구분자를 제외한 프레임이며, 아니면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The completed frame without its delimiter, or <see langword="null"/> when incomplete.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>완전한 프레임을 만들었으면 <see langword="true"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para><see langword="true"/> when a complete frame was produced.</para>
    /// \endif
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// \if KO
    /// <para>프레임이 최대 허용 길이를 초과한 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the frame exceeds the maximum allowed length.</para>
    /// \endif
    /// </exception>
    private bool TryConsumeBufferedBytes(
        FrameReadBuffer readBuffer,
        List<byte> frame,
        out byte[]? result)
    {
        result = null;

        lock (readBuffer.SyncRoot)
        {
            while (readBuffer.Pending.Count > 0)
            {
                frame.Add(readBuffer.Pending.Dequeue());

                if (frame.Count > _maxFrameLength)
                {
                    throw new InvalidDataException(
                        $"Frame length exceeded. MaxFrameLength={_maxFrameLength}");
                }

                if (!EndsWithDelimiter(frame))
                {
                    continue;
                }

                frame.RemoveRange(
                    frame.Count - _delimiter.Length,
                    _delimiter.Length);

                result = frame.ToArray();
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// \if KO
    /// <para>현재 프레임이 구성된 구분자 바이트로 끝나는지 확인합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Determines whether the current frame ends with the configured delimiter bytes.</para>
    /// \endif
    /// </summary>
    /// <param name="frame">
    /// \if KO
    /// <para>끝부분을 검사할 프레임입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The frame whose ending is inspected.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>구분자로 끝나면 <see langword="true"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para><see langword="true"/> when the frame ends with the delimiter.</para>
    /// \endif
    /// </returns>
    private bool EndsWithDelimiter(List<byte> frame)
    {
        if (frame.Count < _delimiter.Length)
        {
            return false;
        }

        var start = frame.Count - _delimiter.Length;

        for (var index = 0; index < _delimiter.Length; index++)
        {
            if (frame[start + index] != _delimiter[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// \if KO
    /// <para>스트림별로 아직 프레임으로 완성되지 않은 바이트와 동기화 객체를 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores synchronization state and bytes that have not yet formed a complete frame for a stream.</para>
    /// \endif
    /// </summary>
    private sealed class FrameReadBuffer
    {
        /// <summary>
        /// \if KO
        /// <para>대기 바이트 큐에 대한 동시 접근을 직렬화하는 동기화 객체를 가져옵니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets the synchronization object that serializes access to the pending-byte queue.</para>
        /// \endif
        /// </summary>
        public object SyncRoot { get; } = new();

        /// <summary>
        /// \if KO
        /// <para>다음 프레임 해석에서 이어서 처리할 수신 바이트 큐를 가져옵니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets the received-byte queue to resume processing during the next frame decode.</para>
        /// \endif
        /// </summary>
        public Queue<byte> Pending { get; } = [];
    }
}
