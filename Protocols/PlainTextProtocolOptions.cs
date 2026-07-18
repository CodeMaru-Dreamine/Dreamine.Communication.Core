using System.Text;
using System.Threading;

namespace Dreamine.Communication.Core.Protocols;

/// <summary>
/// \if KO
/// <para>일반 텍스트 프로토콜 어댑터의 인코딩과 메시지 메타데이터를 구성합니다.</para>
/// \endif
/// \if EN
/// <para>Configures encoding and message metadata for the plain-text protocol adapter.</para>
/// \endif
/// </summary>
public sealed class PlainTextProtocolOptions
{
    /// <summary>
    /// \if KO
    /// <para>UTF-8 인코딩의 표준 표시 이름입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The standard display name for UTF-8 encoding.</para>
    /// \endif
    /// </summary>
    public const string Utf8EncodingName = "UTF-8";

    /// <summary>
    /// \if KO
    /// <para>한국어 Windows ANSI 코드 페이지 949의 표시 이름입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The display name for Korean Windows ANSI code page 949.</para>
    /// \endif
    /// </summary>
    public const string KoreanCodePage949EncodingName = "CP949";

    /// <summary>
    /// \if KO
    /// <para>is Code Page Provider Registered 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the is code page provider registered value.</para>
    /// \endif
    /// </summary>
    private static int _isCodePageProviderRegistered;

    /// <summary>
    /// \if KO
    /// <para>외부 일반 텍스트 송수신에 사용할 문자열 인코딩을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the text encoding used for external plain-text input and output.</para>
    /// \endif
    /// </summary>
    public Encoding Encoding { get; init; } = CreateEncoding(Utf8EncodingName);

    /// <summary>
    /// \if KO
    /// <para>디코딩할 때 생성되는 메시지의 라우트를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the route assigned to messages created during decoding.</para>
    /// \endif
    /// </summary>
    public string Route { get; init; } = "external.text";

    /// <summary>
    /// \if KO
    /// <para>디코딩할 때 생성되는 메시지의 이름을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the name assigned to messages created during decoding.</para>
    /// \endif
    /// </summary>
    public string Name { get; init; } = "External.Text";

    /// <summary>
    /// \if KO
    /// <para>디코딩한 문자열 페이로드를 Dreamine 내부 표준 UTF-8로 정규화할지 여부를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets whether decoded text payloads are normalized to Dreamine's internal UTF-8 format.</para>
    /// \endif
    /// </summary>
    public bool NormalizePayloadToUtf8 { get; init; } = true;

    /// <summary>
    /// \if KO
    /// <para>표시 이름에 해당하는 엄격한 문자열 인코딩을 생성합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Creates a strict text encoding for the specified display name.</para>
    /// \endif
    /// </summary>
    /// <param name="encodingName">
    /// \if KO
    /// <para>인코딩 표시 이름입니다. 비어 있으면 UTF-8을 사용하며 UTF-8, CP949 및 시스템 등록 인코딩을 지원합니다.</para>
    /// \endif
    /// \if EN
    /// <para>The encoding display name; empty values use UTF-8, while UTF-8, CP949, and system-registered encodings are supported.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>요청한 표시 이름에 해당하는 인코딩입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The encoding that corresponds to the requested display name.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para>등록되지 않았거나 지원하지 않는 인코딩 이름인 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when the encoding name is unregistered or unsupported.</para>
    /// \endif
    /// </exception>
    public static Encoding CreateEncoding(string? encodingName)
    {
        if (string.IsNullOrWhiteSpace(encodingName))
        {
            return new UTF8Encoding(false, true);
        }

        if (string.Equals(encodingName, Utf8EncodingName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(encodingName, "UTF8", StringComparison.OrdinalIgnoreCase))
        {
            return new UTF8Encoding(false, true);
        }

        if (string.Equals(encodingName, KoreanCodePage949EncodingName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(encodingName, "949", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(encodingName, "ks_c_5601-1987", StringComparison.OrdinalIgnoreCase))
        {
            EnsureCodePageProviderRegistered();
            return Encoding.GetEncoding(949);
        }

        EnsureCodePageProviderRegistered();
        return Encoding.GetEncoding(encodingName);
    }

    /// <summary>
    /// \if KO
    /// <para>레거시 코드 페이지 인코딩 공급자를 프로세스에 한 번만 등록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Registers the legacy code-page encoding provider once per process.</para>
    /// \endif
    /// </summary>
    private static void EnsureCodePageProviderRegistered()
    {
        if (Interlocked.Exchange(ref _isCodePageProviderRegistered, 1) == 1)
        {
            return;
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }
}
