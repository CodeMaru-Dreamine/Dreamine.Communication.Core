using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;
using Dreamine.Communication.Core.Serialization;

namespace Dreamine.Communication.Core.Protocols;

/// <summary>
/// \if KO
/// <para>Dreamine 표준 메시지 봉투와 JSON 바이트 간 변환을 수행합니다.</para>
/// \endif
/// \if EN
/// <para>Converts between Dreamine-standard message envelopes and JSON bytes.</para>
/// \endif
/// </summary>
/// <remarks>
/// \if KO
/// <para>기존 Dreamine 내부 통신의 메시지 봉투 JSON 직렬화 형식을 유지합니다.</para>
/// \endif
/// \if EN
/// <para>Preserves the message-envelope JSON serialization format used by existing Dreamine communication.</para>
/// \endif
/// </remarks>
public sealed class DreamineEnvelopeProtocolAdapter : IMessageProtocolAdapter
{
    /// <summary>
    /// \if KO
    /// <para>serializer 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the serializer value.</para>
    /// \endif
    /// </summary>
    private readonly IMessageSerializer _serializer;

    /// <summary>
    /// \if KO
    /// <para>기본 JSON 직렬화기로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with the default JSON serializer.</para>
    /// \endif
    /// </summary>
    public DreamineEnvelopeProtocolAdapter()
        : this(new JsonMessageSerializer())
    {
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 메시지 직렬화기로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with the specified message serializer.</para>
    /// \endif
    /// </summary>
    /// <param name="serializer">
    /// \if KO
    /// <para>메시지 봉투를 변환할 직렬화기입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The serializer used to convert message envelopes.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="serializer"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="serializer"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public DreamineEnvelopeProtocolAdapter(IMessageSerializer serializer)
    {
        _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
    }

    /// <summary>
    /// \if KO
    /// <para>Dreamine 메시지 봉투 JSON을 내부 메시지로 역직렬화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Deserializes Dreamine message-envelope JSON into an internal message.</para>
    /// \endif
    /// </summary>
    /// <param name="payload">
    /// \if KO
    /// <para>수신한 메시지 봉투 JSON 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The received message-envelope JSON bytes.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>역직렬화된 Dreamine 표준 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The deserialized Dreamine-standard message.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="payload"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="payload"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public MessageEnvelope Decode(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return _serializer.Deserialize(payload);
    }

    /// <summary>
    /// \if KO
    /// <para>내부 메시지를 Dreamine 표준 JSON 바이트로 직렬화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Serializes an internal message to Dreamine-standard JSON bytes.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>직렬화할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to serialize.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>송신할 Dreamine 표준 JSON 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>Dreamine-standard JSON bytes ready for transmission.</para>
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
    public byte[] Encode(MessageEnvelope message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return _serializer.Serialize(message);
    }
}
