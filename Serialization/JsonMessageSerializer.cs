using System;
using System.Text.Json;
using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Serialization;

/// <summary>
/// \if KO
/// <para><see cref="JsonSerializer"/>를 사용해 메시지 봉투를 UTF-8 JSON으로 변환합니다.</para>
/// \endif
/// \if EN
/// <para>Converts message envelopes to and from UTF-8 JSON using <see cref="JsonSerializer"/>.</para>
/// \endif
/// </summary>
public sealed class JsonMessageSerializer : IMessageSerializer
{
    /// <summary>
    /// \if KO
    /// <para>options 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the options value.</para>
    /// \endif
    /// </summary>
    private readonly JsonSerializerOptions _options;

    /// <summary>
    /// \if KO
    /// <para>대소문자를 구분하지 않는 기본 JSON 옵션으로 직렬화기를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the serializer with default case-insensitive JSON options.</para>
    /// \endif
    /// </summary>
    public JsonMessageSerializer()
    {
        _options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 JSON 옵션으로 직렬화기를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the serializer with the specified JSON options.</para>
    /// \endif
    /// </summary>
    /// <param name="options">
    /// \if KO
    /// <para>직렬화와 역직렬화에 사용할 옵션입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The options used for serialization and deserialization.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="options"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="options"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public JsonMessageSerializer(JsonSerializerOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// \if KO
    /// <para>메시지를 UTF-8 JSON 바이트 배열로 직렬화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Serializes a message to a UTF-8 JSON byte array.</para>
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
    /// <para>직렬화된 UTF-8 JSON 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The serialized UTF-8 JSON bytes.</para>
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
    /// <exception cref="JsonException">
    /// \if KO
    /// <para>메시지를 JSON으로 직렬화할 수 없는 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when the message cannot be serialized as JSON.</para>
    /// \endif
    /// </exception>
    public byte[] Serialize(MessageEnvelope message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return JsonSerializer.SerializeToUtf8Bytes(message, _options);
    }

    /// <summary>
    /// \if KO
    /// <para>UTF-8 JSON 바이트를 메시지로 역직렬화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Deserializes UTF-8 JSON bytes into a message.</para>
    /// \endif
    /// </summary>
    /// <param name="data">
    /// \if KO
    /// <para>역직렬화할 UTF-8 JSON 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The UTF-8 JSON bytes to deserialize.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>역직렬화된 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The deserialized message.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="data"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="data"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="JsonException">
    /// \if KO
    /// <para>입력이 올바른 메시지 JSON이 아닌 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when the input is not valid message JSON.</para>
    /// \endif
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// \if KO
    /// <para>역직렬화 결과가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when deserialization produces <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public MessageEnvelope Deserialize(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var message = JsonSerializer.Deserialize<MessageEnvelope>(data, _options);

        if (message is null)
        {
            throw new InvalidOperationException("Failed to deserialize MessageEnvelope.");
        }

        return message;
    }
}
