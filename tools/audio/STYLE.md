# Style: Cluck Wars

Project style, read from the Cluck Wars generators and briefs. It is NOT library code: an audio-designer reads it, a generator author imitates it.

## Tone
A kids' game. Toy-box, farmyard and cartoon sounds: wood, eggshell, felt, little whistles. Nothing harsh, gory or scary. Even "nothing happened" sounds are friendly (a shrug, not a buzzer). Source: `docs/audio/sfx-brief-2026-11-07.md`.

## Voices (instrument recipes already in the generators)
- **Wooden tok / thunk / click** (`ui_tap`, `ui_back`, `equip_thunk`, `slot_arm`): `modal()` damped partials plus a short band-passed noise burst. Softer back/cancel = slower attack and a low-pass.
- **Rubber stamp + jingle** (`ready_stamp`): sine thump with falling pitch, rubber modal body, low-passed noise slap, two inharmonic bell notes (E6, B6).
- **Marimba tick** (`countdown_tick`): C6 modal with a click. **Marimba lead** (`match_music.py` `marimba()`): modal bar, partials about 1 : 3.93 : 9.2.
- **Banjo / pluck** (`pluck`, `banjo`): additive string, higher partials decay faster, slight inharmonicity, a "chick" stab on offbeats.
- **Whistle lead** (`music.py` `whistle()`): sine with late vibrato (5.6 Hz) and a pitch scoop.
- **Cluck** (`cluck_warrior/speedy/fatty/assassin`): `syllable()` = glottal-style source with F0 contour, formant band-passes, roughness (rasp), a sub-octave, a breath band. One formant set and F0 range per class: warrior low and gruff, speedy high and quick, fatty low and round, assassin hiss then a sly falling cluck.
- **Brass fanfare** (`match_sting`): saw stacks through a brightness envelope, snare-like roll, cymbal and timpani on the chord.

## Music
Menu: G major, 120 BPM, 16 bars, boom-chick with a plucked lead (bars 1-8) and a whistle lead (bars 9-16). Match: A major, 128 BPM, 16 bars, four-on-the-floor kick, clap on 2 and 4, 16th shaker, bouncing octave bass, banjo offbeat chicks, marimba lead (bars 1-8), banjo lead plus marimba arpeggios (bars 9-16); the intense variant adds tambourine, louder 16ths, an octave-doubled lead and a pickup kick.

## Feedback sounds
Each cue has a visual twin that carries the same message with sound off; a brief names it. Cues played at call volume 1.0 are mastered to the convention; a quieter cue is quieter in the master (`SFX_LEVEL`), because the registry has no per-cue volume.
