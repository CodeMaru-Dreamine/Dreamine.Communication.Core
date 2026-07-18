using System.Text;
using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Protocols;

/// <summary>
/// \if KO
/// <para>외부 일반 텍스트 데이터와 Dreamine 메시지 봉투를 상호 변환합니다.</para>
/// \endif
/// \if EN
/// <para>Converts between external plain-text data and Dreamine message envelopes.</para>
/// \endif
/// </summary>
public sealed class PlainTextProtocolAdapter : IMessageProtocolAdapter
{
    /// <summary>
    /// \if KO
    /// <para>encoding 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the encoding value.</para>
    /// \endif
    /// </summary>
    private readonly Encoding _encoding;
    /// <summary>
    /// \if KO
    /// <para>route 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the route value.</para>
    /// \endif
    /// </summary>
    private readonly string _route;
    /// <summary>
    /// \if KO
    /// <para>name 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the name value.</para>
    /// \endif
    /// </summary>
    private readonly string _name;

    /// <summary>
    /// \if KO
    /// <para>기본 일반 텍스트 설정으로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with default plain-text settings.</para>
    /// \endif
    /// </summary>
    public PlainTextProtocolAdapter()
        : this(new PlainTextProtocolOptions())
    {
    }

    /// <summary>
    /// \if KO
    /// <para>인코딩과 메시지 메타데이터를 지정하여 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with an encoding and message metadata.</para>
    /// \endif
    /// </summary>
    /// <param name="encoding">
    /// \if KO
    /// <para>외부 텍스트 송수신에 사용할 인코딩입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The encoding used for external text input and output.</para>
    /// \endif
    /// </param>
    /// <param name="route">
    /// \if KO
    /// <para>디코딩한 메시지에 지정할 라우트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The route assigned to decoded messages.</para>
    /// \endif
    /// </param>
    /// <param name="name">
    /// \if KO
    /// <para>디코딩한 메시지에 지정할 이름입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The name assigned to decoded messages.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="encoding"/>이 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="encoding"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para><paramref name="route"/> 또는 <paramref name="name"/>이 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="route"/> or <paramref name="name"/> is empty.</para>
    /// \endif
    /// </exception>
    public PlainTextProtocolAdapter(
        Encoding encoding,
        string route,
        string name)
        : this(new PlainTextProtocolOptions
        {
            Encoding = encoding ?? throw new ArgumentNullException(nameof(encoding)),
            Route = route,
            Name = name
        })
    {
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 일반 텍스트 설정으로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with the specified plain-text options.</para>
    /// \endif
    /// </summary>
    /// <param name="options">
    /// \if KO
    /// <para>인코딩과 메시지 메타데이터 설정입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The encoding and message metadata settings.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="options"/> 또는 해당 인코딩이 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="options"/> or its encoding is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para>설정의 라우트 또는 이름이 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the configured route or name is empty.</para>
    /// \endif
    /// </exception>
    public PlainTextProtocolAdapter(PlainTextProtocolOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Route);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Name);

        _encoding = options.Encoding ?? throw new ArgumentNullException(nameof(options.Encoding));
        _route = options.Route;
        _name = options.Name;
        NormalizePayloadToUtf8 = options.NormalizePayloadToUtf8;
    }

    /// <summary>
    /// \if KO
    /// <para>디코딩한 텍스트 페이로드를 내부 UTF-8 형식으로 정규화할지 여부를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets whether decoded text payloads are normalized to the internal UTF-8 format.</para>
    /// \endif
    /// </summary>
    public bool NormalizePayloadToUtf8 { get; }

    /// <summary>
    /// \if KO
    /// <para>외부 인코딩의 텍스트 바이트를 Dreamine 메시지 봉투로 변환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Converts externally encoded text bytes into a Dreamine message envelope.</para>
    /// \endif
    /// </summary>
    /// <param name="payload">
    /// \if KO
    /// <para>수신한 텍스트 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The received text bytes.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>구성된 라우트, 이름 및 텍스트 헤더를 가진 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A message containing the configured route, name, and text headers.</para>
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
    /// <exception cref="DecoderFallbackException">
    /// \if KO
    /// <para>바이트가 구성된 인코딩에 유효하지 않은 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when the bytes are invalid for the configured encoding.</para>
    /// \endif
    /// </exception>
    public MessageEnvelope Decode(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var text = _encoding.GetString(payload);

        return new MessageEnvelope
        {
            Name = _name,
            Route = _route,
            Payload = NormalizePayloadToUtf8
                ? Encoding.UTF8.GetBytes(text)
                : _encoding.GetBytes(text),
            Headers = new Dictionary<string, string>
            {
                ["ContentType"] = "text/plain",
                ["Protocol"] = "PlainText",
                ["ExternalEncoding"] = _encoding.WebName
            }
        };
    }

    /// <summary>
    /// \if KO
    /// <para>메시지의 UTF-8 페이로드를 외부 인코딩의 텍스트 바이트로 변환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Converts a message's UTF-8 payload into externally encoded text bytes.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>송신할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to send.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>외부 시스템으로 송신할 텍스트 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The text bytes to send to the external system.</para>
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

        if (message.Payload.Length == 0)
        {
            return [];
        }

        var text = Encoding.UTF8.GetString(message.Payload);
        return _encoding.GetBytes(text);
    }
}
