using System.Text;

namespace Dreamine.Communication.Core.Protocols;

/// <summary>
/// \if KO
/// <para>원시 JSON 프로토콜 어댑터의 인코딩과 기본 메시지 메타데이터를 구성합니다.</para>
/// \endif
/// \if EN
/// <para>Configures encoding and default message metadata for the raw JSON protocol adapter.</para>
/// \endif
/// </summary>
public sealed class RawJsonProtocolOptions
{
    /// <summary>
    /// \if KO
    /// <para>외부 원시 JSON 송수신에 사용할 문자열 인코딩을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the text encoding used for external raw JSON input and output.</para>
    /// \endif
    /// </summary>
    public Encoding Encoding { get; init; } = PlainTextProtocolOptions.CreateEncoding(PlainTextProtocolOptions.Utf8EncodingName);

    /// <summary>
    /// \if KO
    /// <para>JSON에서 라우트를 추출하지 못했을 때 사용할 기본 라우트를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the default route used when no route can be extracted from JSON.</para>
    /// \endif
    /// </summary>
    public string DefaultRoute { get; init; } = "external.json";

    /// <summary>
    /// \if KO
    /// <para>JSON에서 이름을 추출하지 못했을 때 사용할 기본 메시지 이름을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the default message name used when no name can be extracted from JSON.</para>
    /// \endif
    /// </summary>
    public string DefaultName { get; init; } = "External.Json";

    /// <summary>
    /// \if KO
    /// <para>디코딩한 JSON 페이로드를 Dreamine 내부 표준 UTF-8로 정규화할지 여부를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets whether decoded JSON payloads are normalized to Dreamine's internal UTF-8 format.</para>
    /// \endif
    /// </summary>
    public bool NormalizePayloadToUtf8 { get; init; } = true;
}
