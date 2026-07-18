using System.Buffers;

namespace Dreamine.Communication.Core.Framing;

/// <summary>
/// \if KO
/// <para>현재 수신 가능한 바이트를 즉시 하나의 원시 메시지 프레임으로 처리합니다.</para>
/// \endif
/// \if EN
/// <para>Treats the bytes currently available for reading as one raw message frame.</para>
/// \endif
/// </summary>
/// <remarks>
/// \if KO
/// <para>TCP 자체에는 메시지 경계가 없으므로 테스트 도구나 단순 문자열 통신을 위한 호환 모드입니다. 업무 프로토콜에는 길이 접두사 또는 구분자 코덱을 권장합니다.</para>
/// \endif
/// \if EN
/// <para>Because TCP has no message boundaries, this is a compatibility mode for test tools or simple text communication. Prefer a length-prefixed or delimiter codec for application protocols.</para>
/// \endif
/// </remarks>
public sealed class RawAvailableMessageFrameCodec : IMessageFrameCodec
{
    /// <summary>
    /// \if KO
    /// <para>buffer Size 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the buffer size value.</para>
    /// \endif
    /// </summary>
    private readonly int _bufferSize;

    /// <summary>
    /// \if KO
    /// <para>기본 8KiB 수신 버퍼로 코덱을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the codec with the default 8 KiB receive buffer.</para>
    /// \endif
    /// </summary>
    public RawAvailableMessageFrameCodec()
        : this(8192)
    {
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 수신 버퍼 크기로 코덱을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the codec with the specified receive buffer size.</para>
    /// \endif
    /// </summary>
    /// <param name="bufferSize">
    /// \if KO
    /// <para>한 번의 읽기에 사용할 최대 버퍼 바이트 수입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The maximum buffer size in bytes used for one read.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// \if KO
    /// <para>값이 0 이하인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the value is zero or negative.</para>
    /// \endif
    /// </exception>
    public RawAvailableMessageFrameCodec(int bufferSize)
    {
        if (bufferSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bufferSize));
        }

        _bufferSize = bufferSize;
    }

    /// <summary>
    /// \if KO
    /// <para>길이 또는 구분자를 추가하지 않고 페이로드를 그대로 비동기 기록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously writes the payload without adding a length or delimiter.</para>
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
    /// <para>그대로 기록할 메시지 데이터입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message data written unchanged.</para>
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
    /// <para>비동기 쓰기 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing the asynchronous write.</para>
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
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// \if KO
    /// <para>스트림에서 현재 수신 가능한 데이터를 한 번 읽어 하나의 프레임으로 반환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Performs one read and returns the currently available data as a single frame.</para>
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
    /// <para>읽은 바이트이며, 스트림이 종료되면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The bytes read, or <see langword="null"/> when the stream has ended.</para>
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

        var buffer = ArrayPool<byte>.Shared.Rent(_bufferSize);

        try
        {
            var read = await stream.ReadAsync(
                    buffer.AsMemory(0, _bufferSize),
                    cancellationToken)
                .ConfigureAwait(false);

            if (read == 0)
            {
                return null;
            }

            var payload = new byte[read];
            Buffer.BlockCopy(buffer, 0, payload, 0, read);

            return payload;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
