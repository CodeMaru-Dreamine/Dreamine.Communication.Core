using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Dreamine.Communication.Core.Framing;

/// <summary>
/// \if KO
/// <para>바이트 스트림에서 완전한 메시지 프레임을 읽고 쓰는 계약입니다.</para>
/// \endif
/// \if EN
/// <para>Defines how complete message frames are read from and written to a byte stream.</para>
/// \endif
/// </summary>
public interface IMessageFrameCodec
{
    /// <summary>
    /// \if KO
    /// <para>하나의 메시지 페이로드를 프레임 형식으로 스트림에 비동기 기록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously writes one message payload to a stream using the codec's frame format.</para>
    /// \endif
    /// </summary>
    /// <param name="stream">
    /// \if KO
    /// <para>프레임을 기록할 쓰기 가능한 스트림입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The writable stream to which the frame is written.</para>
    /// \endif
    /// </param>
    /// <param name="payload">
    /// \if KO
    /// <para>프레임에 포함할 메시지 데이터입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message data to include in the frame.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>비동기 쓰기 작업의 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the asynchronous write.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 프레임 쓰기 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task that represents the asynchronous frame write.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="stream"/> 또는 <paramref name="payload"/>가 <see langword="null"/>인 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when <paramref name="stream"/> or <paramref name="payload"/> is <see langword="null"/>.</para>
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
    Task WriteFrameAsync(
        Stream stream,
        byte[] payload,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// \if KO
    /// <para>스트림에서 하나의 완전한 메시지 프레임을 비동기적으로 읽습니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously reads one complete message frame from a stream.</para>
    /// \endif
    /// </summary>
    /// <param name="stream">
    /// \if KO
    /// <para>프레임을 읽을 읽기 가능한 스트림입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The readable stream from which the frame is read.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>비동기 읽기 작업의 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the asynchronous read.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>프레임에서 추출한 메시지 데이터이며, 데이터 없이 스트림이 끝나면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message data extracted from the frame, or <see langword="null"/> when the stream ends without data.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="stream"/>이 <see langword="null"/>인 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when <paramref name="stream"/> is <see langword="null"/>.</para>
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
    Task<byte[]?> ReadFrameAsync(
        Stream stream,
        CancellationToken cancellationToken = default);
}
