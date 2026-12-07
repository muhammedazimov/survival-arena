# Survival Arena Development Standards

- Follow SOLID principles where practical, prefer composition over inheritance, and keep implementations simple without unnecessary abstractions.
- Build modular MonoBehaviour components with clear responsibilities.
- Use namespaces under `SurvivalArena` and meaningful English names.
- Prefer private serialized fields over public mutable fields.
- Use C# events for loosely coupled communication when appropriate.
- Avoid unnecessary singletons and global state.
- Avoid expensive operations and repeated allocations in `Update()`; cache component references when appropriate.
- Use ScriptableObjects for configurable game data when beneficial.
- Write comments only when they add value.
- Maintain compatibility with Unity 6.6, macOS, and WebGL.
- Preserve Unity `.meta` files and asset GUIDs.
- Never manually modify generated `Library`, `Temp`, `Logs`, or `UserSettings` files.
- Do not install packages without approval.
- Do not introduce paid assets or assets with incompatible licenses.
- Keep code, documentation, and Git commit messages in English.
- Do not create commits or push changes without explicit approval.
- Develop incrementally and validate each milestone before proceeding.
