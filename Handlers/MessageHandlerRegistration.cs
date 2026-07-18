using System;
using System.Threading;
using System.Threading.Tasks;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Handlers;

/// <summary>
/// \if KO
/// <para>메시지 라우트와 비동기 처리기를 하나의 등록 정보로 묶습니다.</para>
/// \endif
/// \if EN
/// <para>Associates a message route with an asynchronous message handler.</para>
/// \endif
/// </summary>
public sealed class MessageHandlerRegistration
{
    /// <summary>
    /// \if KO
    /// <para>지정한 라우트와 처리기로 <see cref="MessageHandlerRegistration"/>을 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes a <see cref="MessageHandlerRegistration"/> with the specified route and handler.</para>
    /// \endif
    /// </summary>
    /// <param name="route">
    /// \if KO
    /// <para>처리기가 수신할 메시지 라우트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message route received by the handler.</para>
    /// \endif
    /// </param>
    /// <param name="handler">
    /// \if KO
    /// <para>메시지를 처리할 비동기 대리자입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The asynchronous delegate that processes a message.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para><paramref name="route"/>가 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="route"/> is empty.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="handler"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="handler"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public MessageHandlerRegistration(
        string route,
        Func<MessageEnvelope, CancellationToken, Task> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentNullException.ThrowIfNull(handler);

        Route = route;
        Handler = handler;
    }

    /// <summary>
    /// \if KO
    /// <para>등록된 메시지 라우트를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the registered message route.</para>
    /// \endif
    /// </summary>
    public string Route { get; }

    /// <summary>
    /// \if KO
    /// <para>등록된 비동기 메시지 처리기를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the registered asynchronous message handler.</para>
    /// \endif
    /// </summary>
    public Func<MessageEnvelope, CancellationToken, Task> Handler { get; }
}
