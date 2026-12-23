# NFM World AI template

A starting point for an [NFM World](https://github.com/needforrewrite/NFM-World) computer driver.

## Set up

1. On GitHub choose **Use this template**, then clone your copy.
2. Install the [.NET 11 SDK](https://dotnet.microsoft.com/download).
3. Copy `Local.props.example` to `Local.props` and set `NfmWorldDir` to your game folder
   (or set the `NFMWORLD_DIR` environment variable).
4. Change `PluginId` in `MyAi.csproj`. It names the folder the game loads from.
5. Set `NfmWorldSdkVersion` in `Directory.Build.props` to your game's version. The default `*-*` takes the newest
   SDK, including development builds; a plugin built against another version may fail to load.

## Build and test

```sh
dotnet build
```

A build copies the plugin to `<game>/data/ais/<PluginId>/ai.dll`. In the game, open the developer console
(`` ` `` by default; see Settings > Controls) and run:

```
ai my-ai [stage] [bots] [key=value ...]
ai my-ai nfm2/1_introductory 3 lookahead=900
```

To iterate, edit, `dotnet build`, and run the command again: the game loads the new file without restarting.
Load errors and your `Logging` output appear in the console.

The command starts a PvP race where every opponent uses your AI with those parameters.

## Writing the driver

`RunAi` is called every tick (63 a second). Write the car's whole `Control` each time: inputs are not cleared for you.
Declare settings with `[assembly: AiParameter]` and read them from `Parameters`. The campaign editor shows `Values` as
a dropdown, and a number with `Min` and `Max` as a slider moving in steps of `Increment` (1 unless set; use a fraction
for decimals) that rests at `Default`. `CampSpots = true` offers the
stage's camp spots (`CurrentStage.StageLoader.CampSpots`) and stores the chosen ids separated by commas. Anything else
is a text field. Campaign files can hold other values, so check
what you read.

## Using it elsewhere

- **Campaigns:** `ai(my-ai)` or `carai(<car>,my-ai)`, with `aiparam(key,value)`.
- **Archive:** upload the Release `.dll` on the website with type **Ai**. Campaigns then use `ai(archive/<sha256>)`.


## Sandbox

Plugins run sandboxed: no file, network, process, thread, timer or reflection access, no `unsafe`, and no host
events. A forbidden call throws `SecurityException`, and IL that cannot be verified fails to load.

Simulation code must be deterministic: use `fix64` and `DeterministicRandom`, not `float` or `System.Random`.

## Testing against an unreleased game

In a checkout of the game, pack the SDK and build against it:

```sh
dotnet pack NFMWorld.PluginSdk -c Release -p:PackageVersion=0.0.1-local -o artifacts
cd <your plugin>
dotnet build -p:NfmWorldSdkVersion=0.0.1-local -p:RestoreAdditionalProjectSources=<game checkout>/artifacts
```

Then set `NfmWorldDir` to the game's build output, for example `<game checkout>/NFMWorld/bin/Debug/net11.0`.
