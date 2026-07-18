using System.Text;
using System.Text.Json;
using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Protocols;

/// <summary>
/// \if KO
/// <para>고정 스키마가 없는 외부 JSON을 Dreamine 메시지 봉투로 감싸고 다시 송신 데이터로 변환합니다.</para>
/// \endif
/// \if EN
/// <para>Wraps schema-free external JSON in Dreamine message envelopes and converts it back for transmission.</para>
/// \endif
/// </summary>
public sealed class RawJsonProtocolAdapter : IMessageProtocolAdapter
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
    /// <para>default Route 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the default route value.</para>
    /// \endif
    /// </summary>
    private readonly string _defaultRoute;
    /// <summary>
    /// \if KO
    /// <para>default Name 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the default name value.</para>
    /// \endif
    /// </summary>
    private readonly string _defaultName;

    /// <summary>
    /// \if KO
    /// <para>기본 원시 JSON 설정으로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with default raw JSON settings.</para>
    /// \endif
    /// </summary>
    public RawJsonProtocolAdapter()
        : this(new RawJsonProtocolOptions())
    {
    }

    /// <summary>
    /// \if KO
    /// <para>기본 라우트와 이름을 지정하여 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with a default route and name.</para>
    /// \endif
    /// </summary>
    /// <param name="defaultRoute">
    /// \if KO
    /// <para>JSON에서 라우트를 찾지 못할 때 사용할 값입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The value used when no route is found in JSON.</para>
    /// \endif
    /// </param>
    /// <param name="defaultName">
    /// \if KO
    /// <para>JSON에서 이름을 찾지 못할 때 사용할 값입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The value used when no name is found in JSON.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para>기본 라우트 또는 이름이 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the default route or name is empty.</para>
    /// \endif
    /// </exception>
    public RawJsonProtocolAdapter(string defaultRoute, string defaultName)
        : this(new RawJsonProtocolOptions
        {
            DefaultRoute = defaultRoute,
            DefaultName = defaultName
        })
    {
    }

    /// <summary>
    /// \if KO
    /// <para>외부 인코딩과 기본 메시지 메타데이터로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with an external encoding and default message metadata.</para>
    /// \endif
    /// </summary>
    /// <param name="encoding">
    /// \if KO
    /// <para>외부 JSON 송수신에 사용할 인코딩입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The encoding used for external JSON input and output.</para>
    /// \endif
    /// </param>
    /// <param name="defaultRoute">
    /// \if KO
    /// <para>라우트 추출 실패 시 사용할 값입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The route used when extraction fails.</para>
    /// \endif
    /// </param>
    /// <param name="defaultName">
    /// \if KO
    /// <para>이름 추출 실패 시 사용할 값입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The name used when extraction fails.</para>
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
    /// <para>기본 라우트 또는 이름이 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the default route or name is empty.</para>
    /// \endif
    /// </exception>
    public RawJsonProtocolAdapter(
        Encoding encoding,
        string defaultRoute,
        string defaultName)
        : this(new RawJsonProtocolOptions
        {
            Encoding = encoding ?? throw new ArgumentNullException(nameof(encoding)),
            DefaultRoute = defaultRoute,
            DefaultName = defaultName
        })
    {
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 원시 JSON 설정으로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with the specified raw JSON options.</para>
    /// \endif
    /// </summary>
    /// <param name="options">
    /// \if KO
    /// <para>인코딩과 기본 메시지 메타데이터 설정입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The encoding and default message metadata settings.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para>설정 또는 해당 인코딩이 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the options or their encoding is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para>설정의 기본 라우트 또는 이름이 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the configured default route or name is empty.</para>
    /// \endif
    /// </exception>
    public RawJsonProtocolAdapter(RawJsonProtocolOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.DefaultRoute);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.DefaultName);

        _encoding = options.Encoding ?? throw new ArgumentNullException(nameof(options.Encoding));
        _defaultRoute = options.DefaultRoute;
        _defaultName = options.DefaultName;
        NormalizePayloadToUtf8 = options.NormalizePayloadToUtf8;
    }

    /// <summary>
    /// \if KO
    /// <para>디코딩한 JSON 페이로드를 내부 UTF-8 형식으로 정규화할지 여부를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets whether decoded JSON payloads are normalized to the internal UTF-8 format.</para>
    /// \endif
    /// </summary>
    public bool NormalizePayloadToUtf8 { get; }

    /// <summary>
    /// \if KO
    /// <para>원시 JSON을 분석하여 라우트와 이름을 가진 메시지 봉투로 변환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Parses raw JSON into a message envelope with an extracted route and name.</para>
    /// \endif
    /// </summary>
    /// <param name="payload">
    /// \if KO
    /// <para>수신한 외부 JSON 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The received external JSON bytes.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>JSON 페이로드와 추출한 메타데이터를 가진 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A message containing the JSON payload and extracted metadata.</para>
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
    /// <exception cref="JsonException">
    /// \if KO
    /// <para>페이로드가 올바른 JSON 문서가 아닌 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the payload is not a valid JSON document.</para>
    /// \endif
    /// </exception>
    public MessageEnvelope Decode(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var json = _encoding.GetString(payload);
        string route;
        string name;

        using (var document = JsonDocument.Parse(json))
        {
            var root = document.RootElement;

            route = TryGetString(root, "route")
                    ?? TryGetString(root, "Route")
                    ?? TryGetString(root, "routingKey")
                    ?? TryGetString(root, "topic")
                    ?? TryGetString(root, "type")
                    ?? TryGetString(root, "cmd")
                    ?? _defaultRoute;

            name = TryGetString(root, "name")
                   ?? TryGetString(root, "Name")
                   ?? TryGetString(root, "type")
                   ?? TryGetString(root, "cmd")
                   ?? _defaultName;
        }

        return new MessageEnvelope
        {
            Name = name,
            Route = route,
            Payload = NormalizePayloadToUtf8
                ? Encoding.UTF8.GetBytes(json)
                : _encoding.GetBytes(json),
            Headers = new Dictionary<string, string>
            {
                ["ContentType"] = "application/json",
                ["Protocol"] = "RawJson",
                ["ExternalEncoding"] = _encoding.WebName
            }
        };
    }

    /// <summary>
    /// \if KO
    /// <para>메시지 페이로드 또는 메타데이터를 외부 인코딩의 JSON 바이트로 변환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Converts a message payload or its metadata into externally encoded JSON bytes.</para>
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
    /// <para>외부 시스템으로 송신할 JSON 바이트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The JSON bytes to send to the external system.</para>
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

        if (message.Payload.Length > 0)
        {
            var json = Encoding.UTF8.GetString(message.Payload);
            return _encoding.GetBytes(json);
        }

        var generatedJson = JsonSerializer.Serialize(new
        {
            name = message.Name,
            route = message.Route
        });

        return _encoding.GetBytes(generatedJson);
    }

    /// <summary>
    /// \if KO
    /// <para>JSON 루트에서 지정한 속성을 찾아 문자열 표현으로 반환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Finds a property on the JSON root and returns its string representation.</para>
    /// \endif
    /// </summary>
    /// <param name="root">
    /// \if KO
    /// <para>검색할 JSON 루트 요소입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The JSON root element to search.</para>
    /// \endif
    /// </param>
    /// <param name="propertyName">
    /// \if KO
    /// <para>찾을 속성 이름입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The property name to find.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>속성의 문자열 값이며, 속성이 없으면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The property's string value, or <see langword="null"/> when absent.</para>
    /// \endif
    /// </returns>
    private static string? TryGetString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : property.ToString();
    }
}
