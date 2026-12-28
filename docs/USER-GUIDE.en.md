# Isolate EQ interface guide

## Routing and engine
Keep headphones/DAC as Windows default output. In Windows mixer route only the target app to CABLE Input (not CABLE In 16 Ch). In Isolate EQ select CABLE Output as virtual input and headphones/DAC as physical output. Refresh rescan devices. Start opens stereo WASAPI capture/playback; Stop cuts this path but does not restore Windows routing. Use Restore direct sound to open instructions/mixer and set the target app's output back to Default. Setup guide explains the routing.

## WASAPI buffer
20/40/60 ms is the requested duration for capture and playback buffers, not measured total latency. Start with 20 ms for gaming; if crackling/dropouts occur try 40 ms, then 60 ms for more margin. Stop the engine before changing it. The virtual cable, software buffer, Windows mixer and devices also contribute. Buffer does not change frequency response.

## Equalizer
Enabled / Bypass: enable or skip both filters and preamp while engine stays running. Bypass can be louder; lower listening volume before comparing. The graph shows the combined theoretical response including preamp, not live audio spectrum. Positive response amplifies, negative attenuates. Filters overlap.
Band gain: -12 to +12 dB at each center: 31–125 Hz low end, 250–500 Hz body, 1–4 kHz presence/attack, 6–16 kHz detail/treble. Game sounds overlap; no EQ isolates footsteps or gunshots perfectly.
Preamp: overall attenuation before EQ (-24 to 0 dB), not hardware volume. Reduces clipping from boosting. FPS beta.4 raises 500 Hz to +2 dB, 8 kHz to +1 dB, with remaining bands unchanged and preamp -7.5 dB for theoretical headroom. Transients may still clip; watch the counter. Flat sets bands and preamp to zero. FPS (example) loads the illustrative preset.

## Profiles
Select a saved profile; New saves current settings with optional application association (discovered apps or manual EXE); Import reads native JSON or APO text (approximation if needed); Edit changes name/association; Delete removes a saved profile but keeps current sliders; Save updates selected or creates new; Export writes JSON.
Auto profile detects active audio sessions on the cable and selects a matching profile for a single identified app. Unknown app leads to bypass; multiple apps or active 16-channel output pause auto and keep the current profile. No active session retains current settings. Unsaved changes pause auto. Windows routing is manual.

## Diagnostics
Input level in dBFS: peak before EQ; 0 dBFS digital full scale, -infinity no detected signal (silence, stopped engine or absent routing). It is not headphone sound pressure. Sample rate: captured rate, typically 44.1/48 kHz; resamples if output differs. Audio queue: waiting software buffer, not total latency. Missing frames: frames replaced with silence including startup; growing steadily suggests buffer trouble. Dropped frames: overflow discards stereo frames; continuous growth indicates a problem. Clipped: samples limited at full scale; reduce preamp/boosts if increasing. Received frames: total captured stereo frames, even if silent. Counters reset when engine restarts. Not a hearing-safety measurement.

## Settings / tray
Language (applied immediately on Save, without stopping audio), optional minimize-to-tray for the minimize button, optional Windows start (engine stopped). X hides the window but leaves engine running; double-click tray icon to restore; right click → Exit to quit. Listen at a moderate level.
