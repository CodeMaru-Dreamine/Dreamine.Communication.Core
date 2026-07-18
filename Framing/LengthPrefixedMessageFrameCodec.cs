using System.Buffers.Binary;

namespace Dreamine.Communication.Core.Framing;

/// <summary>
/// \if KO
/// <para>4바이트 빅 엔디언 길이 접두사로 메시지 프레임을 구분합니다.</para>
/// \endif
/// \if EN
/// <para>Frames messages with a four-byte big-endian length prefix.</para>
/// \endif
/// </summary>
public sealed class LengthPrefixedMessageFrameCodec : IMessageFrameCodec
{
    /// <summary>
    /// \if KO
    /// <para>Header Size 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the header size value.</para>
    /// \endif
    /// </summary>
    private const int HeaderSize = 4;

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
    /// <para>최대 프레임 길이 1MiB로 코덱을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the codec with a 1 MiB maximum frame length.</para>
    /// \endif
    /// </summary>
    public LengthPrefixedMessageFrameCodec()
        : this(1024 * 1024)
    {
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 최대 프레임 길이로 코덱을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the codec with the specified maximum frame length.</para>
    /// \endif
    /// </summary>
    /// <param name="maxFrameLength">
    /// \if KO
    /// <para>허용할 최대 페이로드 바이트 수입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The maximum permitted payload size in bytes.</para>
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
    public LengthPrefixedMessageFrameCodec(int maxFrameLength)
    {
        if (maxFrameLength <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxFrameLength));
        }

        _maxFrameLength = maxFrameLength;
    }

    /// <summary>
    /// \if KO
    /// <para>4바이트 길이 접두사와 페이로드를 스트림에 비동기 기록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously writes a four-byte length prefix and payload.</para>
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
    /// <para>프레임에 기록할 메시지 데이터입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message data written in the frame.</para>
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
    /// <exception cref="ArgumentOutOfRangeException">
    /// \if KO
    /// <para>페이로드가 최대 길이를 초과한 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the payload exceeds the maximum length.</para>
    /// \endif
    /// </exception>
    /// <exception cref="InvalidDataException">
    /// \if KO
    /// <para>페이로드 길이가 구성된 최대 프레임 길이를 초과한 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the payload length exceeds the configured maximum frame length.</para>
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

        if (payload.Length > _maxFrameLength)
        {
            throw new InvalidDataException(
                $"Frame length exceeded. Length={payload.Length}, MaxFrameLength={_maxFrameLength}");
        }

        var header = new byte[HeaderSize];
        BinaryPrimitives.WriteInt32BigEndian(header, payload.Length);

        await stream.WriteAsync(header, cancellationToken).ConfigureAwait(false);
        await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// \if KO
    /// <para>길이 접두사와 해당 크기의 페이로드를 비동기 읽습니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously reads a length prefix and its corresponding payload.</para>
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
    /// <para>읽은 페이로드이며, 헤더 전에 스트림이 끝나면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The payload, or <see langword="null"/> when the stream ends before a header.</para>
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
    /// <para>길이가 허용 범위를 벗어나거나 프레임이 불완전한 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the length is invalid or the frame is incomplete.</para>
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

        var header = await ReadExactAsync(stream, HeaderSize, cancellationToken)
            .ConfigureAwait(false);

        if (header is null)
        {
            return null;
        }

        var length = BinaryPrimitives.ReadInt32BigEndian(header);

        if (length < 0 || length > _maxFrameLength)
        {
            throw new InvalidDataException(
                $"Invalid frame length. Length={length}, MaxFrameLength={_maxFrameLength}");
        }

        if (length == 0)
        {
            return Array.Empty<byte>();
        }

        return await ReadExactAsync(stream, length, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// \if KO
    /// <para>요청한 바이트 수를 모두 읽거나 스트림 종료를 만날 때까지 반복해서 읽습니다.</para>
    /// \endif
    /// \if EN
    /// <para>Repeatedly reads until the requested byte count is filled or the stream ends.</para>
    /// \endif
    /// </summary>
    /// <param name="stream">
    /// \if KO
    /// <para>데이터를 읽을 스트림입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The stream to read.</para>
    /// \endif
    /// </param>
    /// <param name="length">
    /// \if KO
    /// <para>정확히 읽을 바이트 수입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The exact number of bytes to read.</para>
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
    /// <para>완성된 버퍼이며, 첫 바이트 전에 스트림이 끝나면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The filled buffer, or <see langword="null"/> when the stream ends before the first byte.</para>
    /// \endif
    /// </returns>
    /// <exception cref="EndOfStreamException">
    /// \if KO
    /// <para>일부 바이트를 읽은 뒤 스트림이 끝난 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the stream ends after only part of the requested data is read.</para>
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
    private static async Task<byte[]?> ReadExactAsync(
        Stream stream,
        int length,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[length];
        var offset = 0;

        while (offset < length)
        {
            var read = await stream.ReadAsync(
                    buffer.AsMemory(offset, length - offset),
                    cancellationToken)
                .ConfigureAwait(false);

            if (read == 0)
            {
                return null;
            }

            offset += read;
        }

        return buffer;
    }
}
