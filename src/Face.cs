using System.Text;
using System.Security;
using System.Globalization;
namespace AudioPilot;

static class Face
{
    public static string Draw(Key key, string name, string state)
    {
        string icon = key.Icon;
        if (icon is "" or "auto")
        {
            string n = name.ToLowerInvariant();
            icon = n.Contains("head") || n.Contains("earbud") ? "phones" :
                n.Contains("display") || n.Contains("nvidia") || n.Contains("hdmi") ? "monitor" : "speaker";
        }
        string path = icon switch
        {
            "phones" => "M40 55V40a32 32 0 0 1 64 0v15M40 42h15v25H45q-5 0-5-5ZM104 42H89v25h10q5 0 5-5Z",
            "monitor" => "M36 12h72v44H36ZM72 56v12M55 68h34M61 34v3M72 25v20M83 30v10",
            "usb" => "M72 64V12m-7 8 7-10 7 10M72 52 51 38V27M72 43 93 30V19M47 26a4 4 0 1 0 8 0a4 4 0 1 0-8 0M89 15h8v8h-8ZM67 64a5 5 0 1 0 10 0a5 5 0 1 0-10 0",
            _ => "M36 30H50L70 13V65L50 48H36ZM83 28Q94 39 83 50M95 17Q116 39 95 61"
        };
        string color = state switch { "ACTIVE" => "#55efb0", "READY" => "#96b9e1", "SET UP" => "#ffd487", _ => "#ff987d" };
        string label = key.Label.Trim();
        if (label == "") label = name.Split(" (")[0].Trim();
        if (label == "") label = "Output";
        var elements = new StringInfo(label);
        if (elements.LengthInTextElements > 12) label = elements.SubstringByTextElements(0,11) + "…";
        int size = Math.Clamp(184 / elements.LengthInTextElements, 15, 26);
        string svg = $"""
        <svg xmlns="http://www.w3.org/2000/svg" width="144" height="144" viewBox="0 0 144 144">
        <rect x="3" y="3" width="138" height="138" rx="19" fill="#0d1726" stroke="{color}" stroke-width="4"/>
        <path d="{path}" fill="none" stroke="{color}" stroke-linecap="round" stroke-linejoin="round" stroke-width="5"/>
        <rect x="17" y="108" width="110" height="27" rx="13" fill="{color}"/>
        <g font-family="Arial,Helvetica,sans-serif" text-anchor="middle" font-weight="bold">
        <text x="72" y="97" font-size="{size}" fill="#ffffff">{SecurityElement.Escape(label)}</text>
        <text x="72" y="128" font-size="18" fill="#0d1726">{state}</text>
        </g></svg>
        """;
        return "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
    }
}
