# Changelog

## [4.0.0] - 2026-12-29

Version 4.0.0 fixes several rare issues found in 3.0.2 through AI assisted fuzzing. In-line with SEMVER semantics the library got bumped to a new major version, since one overload was removed and several more stringent checks have been added that can now throw exceptions on existing code. In most cases 4.0.0 is a drop-in replacement for 3.0.2 though it can generate slightly different paths.

### Breaking changes
- Removed `PathFinder.FindPath(GridPosition start, GridPosition end, Grid grid)`. It guessed the maximum velocity by looking only at connections that start inside the grid. If a grid was connected to nodes outside it, the path it found was not always the fastest. ([#64](https://github.com/roy-t/AStar/issues/64))

  Pass the velocity of the fastest connection yourself:

  ```csharp
  var path = pathFinder.FindPath(start, end, grid, maximumVelocity);
  ```

  This is also faster, because the path finder no longer looks at every connection in the grid before each search.
- Connections with a velocity that is zero, negative or NaN now throw an `ArgumentOutOfRangeException`. Creating a grid with a velocity of NaN does too. Saved grids that contain such a connection can no longer be loaded. Remove those connections and save the grid again before you upgrade. ([#62](https://github.com/roy-t/AStar/pull/62))
- Removed `NodeDto.IncomingEdges`. Saved grids now contain every connection once instead of twice, which makes them about half as large. Grids saved by older versions can still be loaded. ([#81](https://github.com/roy-t/AStar/issues/81))
- The collections in `GridDto` and `NodeDto` are now read-only properties of type `Collection<T>`, instead of arrays and lists that can be replaced.

### Fixed
- Fixed two bugs in the `MinHeap` that could make the path finder return a slower path than necessary, or miss the goal. ([#54](https://github.com/roy-t/AStar/pull/54))

### Changed
- `GridPosition` has a better hash code, which makes it faster as a key in a dictionary or hash set. ([#63](https://github.com/roy-t/AStar/pull/63))
- Passing `null` for a node, grid or array of nodes now throws an `ArgumentNullException` instead of a `NullReferenceException`.
- `GridSerializer.DeSerializeGrid` no longer accepts XML with a DTD, which makes it safer to load files you don't trust.

## [3.0.2] - 2020-08-05

The last version before this changelog was started. See the [release on GitHub](https://github.com/roy-t/AStar/releases/tag/v3.0.2).
