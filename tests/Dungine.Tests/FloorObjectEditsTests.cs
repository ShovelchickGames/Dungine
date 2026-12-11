// 261211_code
// 261211_documentation

using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the changes the map editor's inspector makes to the objects of a floor file.</summary>
public class FloorObjectEditsTests
{
    private static readonly FloorRegistry Registry = FloorRegistry.Default;

    private static FloorDocument Open() => new LegacyFloorFile(
        1, "Test", "In.", new DungeonStart(0, 0, Facing.North), 3, 2,
        ["+#+#+#+", "#     #", "+ + + +", "#     #", "+#+#+#+"]).ToDocument();

    private static FloorObjectType Type(string id) => Registry.FindObject(id)!;

    /// <summary>The names of types and properties get a space before each capital.</summary>
    [Fact]
    public void NamesAreSpacedAndTitled() => Assert.Equal("Magic Seal", FloorObjectEdits.NameOf("magicSeal"));

    /// <summary>A new object has a value for each required property, and the first cell or side it needs is left as a pick.</summary>
    [Fact]
    public void NewObjectsStartWithDefaultsAndAPick()
    {
        var combat = FloorObjectEdits.NewObject(Type("combat"), 1, 1, null);
        Assert.Equal(FloorOptions.RandomMob, combat.Object.Get<string>("mob"));
        Assert.Null(combat.Target);

        var warp = FloorObjectEdits.NewObject(Type("warp"), 1, 1, null);
        Assert.Equal("to", warp.Target);
        Assert.Equal(FloorPropType.Point, warp.TargetKind);

        var rotator = FloorObjectEdits.NewObject(Type("rotator"), 1, 1, null);
        Assert.Equal("CW", rotator.Object.Get<string>("direction"));
    }

    /// <summary>An object is added, found on its cell, changed, and removed again.</summary>
    [Fact]
    public void ObjectsAreAddedFoundChangedAndRemoved()
    {
        FloorDocument floor = Open();
        FloorObject message = FloorObjectEdits.WithProp(FloorObjectEdits.NewObject(Type("message"), 1, 1, null).Object, "text", "Hello");
        floor = FloorObjectEdits.Add(floor, message, Registry);

        InspectedObject found = Assert.Single(FloorObjectEdits.At(floor, 1, 1), item => item.Object.Id == "message");
        Assert.False(found.Mirrored);
        Assert.Equal("Hello", found.Object.Get<string>("text"));

        FloorObject changed = FloorObjectEdits.WithProp(message, "text", "Bye");
        floor = FloorObjectEdits.Replace(floor, message, changed);
        Assert.Contains(FloorObjectEdits.At(floor, 1, 1), item => item.Object.Get<string>("text") == "Bye");

        floor = FloorObjectEdits.Remove(floor, changed);
        Assert.DoesNotContain(FloorObjectEdits.At(floor, 1, 1), item => item.Object.Id == "message");
    }

    /// <summary>A warp also shows on the cell it leads to, marked as belonging to the other cell.</summary>
    [Fact]
    public void AWarpIsMirroredOnItsTarget()
    {
        FloorObject warp = FloorObjectEdits.WithProp(FloorObjectEdits.NewObject(Type("warp"), 0, 0, null).Object, "to", new DungeonPoint(2, 1));
        FloorDocument floor = FloorObjectEdits.Add(Open(), warp, Registry);

        InspectedObject mirror = Assert.Single(FloorObjectEdits.At(floor, 2, 1), item => item.Object.Id == "warp");
        Assert.True(mirror.Mirrored);
    }

    /// <summary>A type that holds one at most cannot be added a second time to the same cell.</summary>
    [Fact]
    public void UniqueTypesAreAddedOnce()
    {
        FloorDocument floor = FloorObjectEdits.Add(Open(), FloorObjectEdits.NewObject(Type("magicSeal"), 1, 1, null).Object, Registry);
        List<InspectedObject> here = FloorObjectEdits.At(floor, 1, 1);

        Assert.False(FloorObjectEdits.CanAdd(Type("magicSeal"), here));
        Assert.True(FloorObjectEdits.CanAdd(Type("specialEvent"), here));
    }

    /// <summary>A change that breaks the file is blamed; a file that was already broken is not blamed for its old faults.</summary>
    [Fact]
    public void ProblemsAreOnlyBlamedOnTheChange()
    {
        FloorDocument good = Open();
        FloorObject outside = new("message", 99, 99, null, new Dictionary<string, object> { ["text"] = "x" });
        FloorDocument bad = good with { Objects = [outside] };

        Assert.Null(FloorObjectEdits.Problem(good, good, Registry));
        Assert.NotNull(FloorObjectEdits.Problem(good, bad, Registry));
        Assert.Null(FloorObjectEdits.Problem(bad, bad, Registry));
    }
}
