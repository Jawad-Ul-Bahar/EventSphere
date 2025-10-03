# Video Slider Directory

This directory contains video files for the EventSphere video slider.

## How to Add Videos

1. **Place your video files** in this directory (`wwwroot/video-slide/slide/`)
2. **Supported formats**: MP4, WebM, AVI
3. **Recommended naming**: `video-1.mp4`, `video-2.mp4`, etc.

## Current Video Files

- `video.mp4` - Main video (your uploaded video)

## Video Requirements

- **Format**: MP4 (recommended) or WebM
- **Resolution**: 1920x1080 (Full HD) or higher
- **Duration**: 30-60 seconds (recommended)
- **File size**: Under 50MB for optimal loading

## How It Works

The video slider automatically:
- ✅ **Plays in loop** - Videos repeat continuously
- ✅ **Auto-plays** - Starts playing when page loads
- ✅ **Responsive** - Adapts to all screen sizes
- ✅ **Muted by default** - Complies with browser autoplay policies
- ✅ **Fullscreen support** - Users can expand to fullscreen
- ✅ **Controls** - Play/pause, mute/unmute, fullscreen buttons

## Customization

To change the video, edit the `_VideoSlider.cshtml` file and update the video source:

```html
<source src="~/video-slide/slide/video.mp4" type="video/mp4">
```

**Current setup**: The video slider is configured to use `video.mp4` from this directory.

## Multiple Videos

To add multiple videos that rotate, you can modify the JavaScript in `_VideoSlider.cshtml` to cycle through different video files.

## Troubleshooting

- **Video not playing**: Check file format and browser compatibility
- **Video not loading**: Verify file path and permissions
- **Autoplay not working**: Some browsers block autoplay - users can click play button
