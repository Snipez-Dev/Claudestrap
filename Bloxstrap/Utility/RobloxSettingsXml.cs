using System.Linq;
using System.Xml.Linq;

namespace Claudestrap;

public static class RobloxSettingsXml
{
    private static XElement? Properties(XDocument doc) => doc.Descendants("Item")
        .FirstOrDefault(i => (string?)i.Attribute("class") == "UserGameSettings")?.Element("Properties");

    public static XElement? Find(XDocument doc, string name)
        => Properties(doc)?.Elements().FirstOrDefault(e => (string?)e.Attribute("name") == name);

    public static void Set(XDocument doc, string type, string name, string value)
    {
        var props = Properties(doc) ?? throw new System.IO.InvalidDataException("UserGameSettings not found in the Roblox settings file.");

        doc.Root!.Elements().Where(e => (string?)e.Attribute("name") == name).Remove();

        var el = Find(doc, name);
        if (el is null) props.Add(new XElement(type, new XAttribute("name", name), value));
        else el.Value = value;
    }
}
