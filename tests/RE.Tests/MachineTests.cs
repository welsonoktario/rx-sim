using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using RE.Engine.Machine;

namespace RE.Tests;

public class MachineTests
{
  [Test]
  public void RealFileLoadsWithFrameAsTheOnlyTopPart()
  {
    Machine machine = MachineLoader.Load( ReadRealFile() );

    machine.Parts.Where( p => p.Parent is null ).Select( p => p.Id ).ShouldBe( ["frame"] );
  }

  [Test]
  public void UnknownParentIsRefused()
  {
    const string json = """
      { "dispensers": 1, "parts": [
        { "id": "frame", "parent": null, "at": [0, 0, 0], "visual": {}, "source": "test" },
        { "id": "orphan", "parent": "ghost", "at": [0, 0, 0], "visual": {}, "source": "test" } ] }
      """;

    Should.Throw<InvalidDataException>( () => MachineLoader.Load( json ) ).Message.ShouldContain( "ghost" );
  }

  [Test]
  public void DispenserCountSetsTheMotorCount()
  {
    string twoDispensers = ReadRealFile();
    string sixDispensers = twoDispensers.Replace( "\"dispensers\": 2", "\"dispensers\": 6" );

    MachineLoader.Load( twoDispensers ).Axes.Count.ShouldBe( 7 );
    MachineLoader.Load( sixDispensers ).Axes.Count.ShouldBe( 11 );
  }

  [Test]
  public void MissingSpeedsGetRecontrolDefaults()
  {
    const string json = """
      { "dispensers": 1, "parts": [
        { "id": "frame", "parent": null, "at": [0, 0, 0], "visual": {}, "source": "test" },
        { "id": "slide", "parent": "frame", "at": [0, 0, 0], "visual": {}, "source": "test",
          "axis": { "device": "test.slide", "type": "slide", "direction": [0, 1, 0], "min": 0, "max": 10,
                    "velocity": 5, "homing": { "velocity": 1, "acceleration": 2 } } } ] }
      """;

    Axis axis = MachineLoader.Load( json ).Axes.Single();

    axis.Acceleration.ShouldBe( 1000 );
    axis.Jerk.ShouldBe( 65000 );
  }

  [Test]
  public async Task MachineIsServedToTheBrowser()
  {
    await using WebApplicationFactory<Program> factory = new();
    using HttpClient client = factory.CreateClient();

    JsonElement machine = await client.GetFromJsonAsync<JsonElement>( "/api/machine" );

    int axisCount = machine.GetProperty( "parts" ).EnumerateArray().Count( p => p.TryGetProperty( "axis", out JsonElement axis ) && axis.ValueKind == JsonValueKind.Object );
    axisCount.ShouldBe( 7 );
  }

  [Test]
  public async Task ShapesAndTiltsReachTheBrowser()
  {
    await using WebApplicationFactory<Program> factory = new();
    using HttpClient client = factory.CreateClient();

    JsonElement machine = await client.GetFromJsonAsync<JsonElement>( "/api/machine" );
    JsonElement[] parts = machine.GetProperty( "parts" ).EnumerateArray().ToArray();

    parts.Any( p => HasArray( p.GetProperty( "visual" ), "cylinder" ) ).ShouldBeTrue();
    parts.Any( p => HasArray( p, "tilt" ) ).ShouldBeTrue();
  }

  private static bool HasArray( JsonElement element, string name )
  {
    return element.TryGetProperty( name, out JsonElement value ) && value.ValueKind == JsonValueKind.Array;
  }

  private static string ReadRealFile()
  {
    DirectoryInfo? dir = new( AppContext.BaseDirectory );
    while( dir is not null && !File.Exists( Path.Combine( dir.FullName, "machine", "cuscus.json" ) ) )
      dir = dir.Parent;

    return File.ReadAllText( Path.Combine( dir!.FullName, "machine", "cuscus.json" ) );
  }
}
