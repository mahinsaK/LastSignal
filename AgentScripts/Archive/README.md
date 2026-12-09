# Archived helper scripts

One-off Editor scripts from building the Coast A preview and Remy's movement (December 2026). They record how
assets were imported and tuned; they are not part of the game and most are not meant to be run again.

- Their checks now live in real tests: `Assets/_LastSignal/Tests/PlayMode/IslandV2Tests.cs` replaces
  `TestRemyMovement`, `TestRemyContinuousMotion`, `TestRemyJumpVariants`, `TestRemyThreeJumps` and `VerifyCoastalPreview`.
- Rerunnable setup lives in the Editor menu: **Last Signal > Setup**, built by `Assets/_LastSignal/Editor/`.
- Several scripts reopen or modify scenes; read one fully before running it.
