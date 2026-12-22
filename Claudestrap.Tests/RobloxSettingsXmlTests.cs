using System.Xml.Linq;

namespace Claudestrap.Tests;

public class RobloxSettingsXmlTests
{
    private const string Xml = """
        <roblox version="4">
          <Item class="UserGameSettings" referent="RBX0"><Properties><bool name="ChatVisible">true</bool></Properties></Item>
          <int name="FramerateCap">9999</int>
        </roblox>
        """;

    [Fact]
    public void ValueGoesIntoUserGameSettingsAndMisplacedOneIsRemoved()
    {
        var doc = XDocument.Parse(Xml);
        Assert.Null(RobloxSettingsXml.Find(doc, "FramerateCap"));

        RobloxSettingsXml.Set(doc, "int", "FramerateCap", "240");
        RobloxSettingsXml.Set(doc, "int", "FramerateCap", "9999");

        Assert.Equal("9999", RobloxSettingsXml.Find(doc, "FramerateCap")!.Value);
        Assert.Single(doc.Descendants("int"));
        Assert.Equal("true", RobloxSettingsXml.Find(doc, "ChatVisible")!.Value);
    }

    [Fact]
    public void UnknownFileIsNotTouched()
        => Assert.Throws<InvalidDataException>(() => RobloxSettingsXml.Set(XDocument.Parse("<robloxSettings/>"), "int", "FramerateCap", "1"));
}
