using System.Text;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Extensions;

/// <summary>
/// \if KO
/// <para><see cref="MessageEnvelope"/> 생성과 페이로드 변환을 위한 편의 기능을 제공합니다.</para>
/// \endif
/// \if EN
/// <para>Provides convenience methods for creating message envelopes and converting their payloads.</para>
/// \endif
/// </summary>
public static class MessageEnvelopeExtensions
{
    /// <summary>
    /// \if KO
    /// <para>메시지의 이진 페이로드를 UTF-8 문자열로 변환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Converts a message's binary payload to a UTF-8 string.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>페이로드를 읽을 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message whose payload is read.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>UTF-8로 디코딩한 페이로드 문자열입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The payload decoded as a UTF-8 string.</para>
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
    public static string GetPayloadAsString(this MessageEnvelope message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return Encoding.UTF8.GetString(message.Payload);
    }

    /// <summary>
    /// \if KO
    /// <para>UTF-8 문자열 페이로드를 가진 새 <see cref="MessageEnvelope"/>를 생성합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Creates a new <see cref="MessageEnvelope"/> with a UTF-8 string payload.</para>
    /// \endif
    /// </summary>
    /// <param name="route">
    /// \if KO
    /// <para>새 메시지의 라우트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The route of the new message.</para>
    /// \endif
    /// </param>
    /// <param name="name">
    /// \if KO
    /// <para>새 메시지의 논리적 이름입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The logical name of the new message.</para>
    /// \endif
    /// </param>
    /// <param name="payload">
    /// \if KO
    /// <para>UTF-8로 인코딩할 문자열입니다. <see langword="null"/>이면 빈 문자열로 처리합니다.</para>
    /// \endif
    /// \if EN
    /// <para>The string to encode as UTF-8; <see langword="null"/> is treated as an empty string.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>지정한 라우트, 이름 및 페이로드를 가진 새 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A new message with the specified route, name, and payload.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para><paramref name="route"/> 또는 <paramref name="name"/>이 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="route"/> or <paramref name="name"/> is empty.</para>
    /// \endif
    /// </exception>
    public static MessageEnvelope FromStringPayload(
        string route,
        string name,
        string payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new MessageEnvelope
        {
            Route = route,
            Name = name,
            Payload = Encoding.UTF8.GetBytes(payload ?? string.Empty)
        };
    }
}
