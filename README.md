# Veloform

A desktop app that generates cycling routes as GPX files, based on your preferences:
distance, total climb, surface type, and where along the ride the climbs happen.

Built with C# / .NET 10 and Avalonia, using OpenStreetMap data.

🚧 Work in progress

## Project structure

```
Veloform/
├── Veloform.Core/          # Routing engine: graph, ride profiles, route search, GPX. No UI.
├── Veloform.GraphBuilder/  # Console app: builds the routing graph from OSM and elevation data
├── Veloform.Cli/           # Console app: route between two points, saved as GPX
├── Veloform.Desktop/       # Avalonia desktop app (UI). Uses Core.
├── Veloform.Tests/         # xUnit tests for Core and GraphBuilder
├── docs/                   # Design notes and data findings
├── data/                   # Local data files (OSM, elevation, graph). Not in the repo
└── Veloform.sln
```

## How it works

1. **GraphBuilder** runs once. It reads the OSM file, keeps the roads a bike can use, cuts them into
   edges at every junction, and gives every point its elevation. The graph is saved to `data/israel.vgraph`
   (about 650,000 nodes and 850,000 edges).
2. **Core** loads the graph and takes two points chosen by the user: where the ride starts and where it ends.
   It snaps each one to the nearest node in the graph, and runs Dijkstra's algorithm
   to find the route with the lowest cost for the chosen ride profile.
3. The route is written as a GPX file.

## Ride profiles

The best route isn't the shortest one, it's the one you'd want to ride. So the search minimizes cost, not distance:

```
edge cost = length in meters × cost factor (used in Dijkstra)
```

A factor of 1 is an ideal road. A factor of 4 means that a detour up to 4 times longer is better than riding there.

| Road type                               | Road        | Gravel | MTB |
| --------------------------------------- | ----------- | ------ | --- |
| Unpaved track                           | not allowed | 1      | 1   |
| Unpaved path                            | not allowed | 1.5    | 1   |
| Cycleway, or paved track/path           | 1           | 1.5    | 2   |
| Quiet road (tertiary, residential, ...) | 1           | 2      | 3   |
| Secondary                               | 1.2         | 4      | 5   |
| Primary                                 | 2           | 7      | 8   |
| Trunk                                   | 4           | 10     | 12  |

Why these values:

- **Road never uses unpaved roads.** Road tires run at high pressure and don't suit dirt, so this is a ban and not a high cost.
- **Gravel and MTB prefer dirt but may use paved roads,** for example to connect two tracks.
- **Busier roads cost more in every profile,** and most of all in gravel and MTB, where the point of the ride is to stay off them.
- **Tracks and paths with no `surface` tag count as unpaved.** Most of them have none, and it's better to miss a paved track than to send a road bike onto dirt.

The values are a starting point, tuned by checking routes on familiar roads. They are defined in
[`RideProfile.cs`](Veloform.Core/RideProfile.cs).

## Try it

Requires the .NET 10 SDK.

1. Download the [Israel and Palestine OSM file](https://download.geofabrik.de/asia/israel-and-palestine.html) (`.osm.pbf`)
   into `data/`, and set its name in `Veloform.GraphBuilder/Program.cs`.
2. Download the Copernicus elevation tiles (about 320 MB) into `data/dem/`. In PowerShell, from the repo root:
   ```powershell
   mkdir data\dem
   foreach ($lat in 29..33) { foreach ($lon in 34..35) {
     $n = "Copernicus_DSM_COG_10_N${lat}_00_E0${lon}_00_DEM"
     curl.exe --fail -o "data\dem\$n.tif" "https://copernicus-dem-30m.s3.amazonaws.com/$n/$n.tif"
   } }
   ```
   One tile (N33 E034) fails with an error, because it is all sea and doesn't exist.
3. Build the graph:
   ```
   cd Veloform.GraphBuilder
   dotnet run -c Release
   ```
4. Find a route (`road`, `gravel` or `mtb`). It is saved to `data/route.gpx`:
   ```
   cd ../Veloform.Cli
   dotnet run -c Release -- 32.6238 35.2899 32.6443 35.1955 gravel
   ```

## Data sources

Map data © OpenStreetMap contributors, available under the [ODbL](https://www.openstreetmap.org/copyright).

Elevation: produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018
provided under COPERNICUS by the European Union and ESA; all rights reserved.
