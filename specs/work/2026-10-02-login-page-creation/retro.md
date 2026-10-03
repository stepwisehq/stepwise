# Lessons and follow-ups

- Direct workspace navigation initializes state differently from client-side navigation
  after login. Focused page tests need complementary coverage of the normal entry journey.
- Authentication and workspace fixtures can skip behavior that is part of the intended
  test. Use UI login and navigation explicitly when those transitions are in scope.
- Workspace synchronization belongs at the routing boundary for all navigation types.
  Page loading has different ownership: reloading after a creation PUSH would reset
  the page's Write mode. Keep these effects separate.
- Default workspace IDs are organization-specific. Validate with a default other than
  ID 1, an active nondefault workspace, and an organization switch.
- Synchronizing route parameters whenever observable organization state changes can
  restore the old route's organization during selection. Synchronize on route changes
  and cancel asynchronous landing redirects when their route or organization changes.
- Preserve the editor-content persistence checks when addressing the existing SignalR
  initialization race.

- Clearing active state on organization changes is insufficient when requests are already
  pending. Capture the request organization and reject stale results after every await
  before applying active state; multi-stage execution loading needs both checks.
