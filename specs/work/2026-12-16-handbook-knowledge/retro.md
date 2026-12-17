# Recording notes

Playwright 1.63's `page.screencast.showActions` adds a red action point for each mouse command, including moves. In a drag this looks like repeated clicking. The recording session kept Playwright's pointer visible, disabled the action dots and automatic cursor transitions, and moved the mouse in small increments between frames.

Browser screenshots omit the native drag image. For capture only, mirror the element passed to `DataTransfer.setDragImage` beside the pointer on drag-over and remove it on drag-end. Keep the mirror out of hit testing. Pause on the actual drop cue before releasing, and check the resulting order and indentation.

Use a wider tree at near-native scale. Capture lossless frames at 2× resolution, then downsample to 336 × 504 and encode at 20 fps with a shared palette. Keep source links relative to the guide. Validate the actual imported file downloads, not just the local preview.
