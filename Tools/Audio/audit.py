"""Reproduce the pre-slice inventory using the original files still in Assets."""
from pathlib import Path
import re
import json

root=Path(__file__).resolve().parents[2]
lab=root/'AudioProduction'
def assess(path):
    n=path.stem
    if path.parent.name=='Foley':
        key=re.sub(r'\d?(Hall|Bay)$','',n)
        if key in ('Arc','Shift'):return 'Replace','Launch and arrival share a blunt report. Separate steel, pressure and the destination return.'
        if key in ('Run','Walk','Land','Slide'):return 'Improve','Keep cadence and room variants. Check recording provenance and add real surface detail after review.'
        if key in ('Heat','Burn'):return 'Improve','Keep the thermal event. Separate combustion, hot metal and unproductive contact after approval.'
        if key in ('Clamp','Pull'):return 'Improve','Preserve the two-part magnetic response and replace ambiguous source layers.'
        return 'Keep','Brief time-change cue has a clear direction. Recheck the mix against the new displacement.'
    if path.parent.name=='Cues':
        if n in ('Tick','Latch'):return 'Improve','Shared wrist and pickup material. Replace the synthetic switch family in a later pass.'
        if n in ('Step','Throw','Slide'):return 'Remove','Editing input retained for historic builds. Avoid shipping redundant intermediate files in Resources after migration.'
        return 'Improve','Retain for compatibility with pickup or link effects while verifying the underlying recording.'
    if path.parent.name=='Audio' and 'Lab' in path.parts:
        if n=='Override':return 'Keep','Timed to the film. Keep its cut points until a separate opening mix is ready.'
        return 'Replace','Original synthetic interface layer lacks the physical return of the glass terminal. Retain for A/B.'
    if 'SciFi Warehouse Kit' in path.parts:
        if n.startswith('pressure_release'):return 'Improve','Possible lift source. Verify license and spatialize the door pair once, avoiding doubled transients.'
        if n=='footstep':return 'Improve','Existing heel input needs source documentation and varied surface responses.'
        if n in ('Fan_St','background_rumble','enginestart'):return 'Remove','Demo machinery has no assigned emitter in the slice. Use only after matching a visible source and confirming rights.'
        return 'Remove','Unrelated demo material or a legacy walking reference. Exclude from new playback and verify provenance before distribution.'
    if n.startswith('SFX_Fire'):return 'Replace','Pack loop implies a large fire. The left blade needs a small pilot and sparse embers. Preserve pack assets.'
    if n=='Transfer_Theme':return 'Replace','Legacy melodic bed does not follow the terminal move. Ownership not confirmed by local credits.'
    if 'Intant' in n:return 'Remove','The credit identifies a commercial media reference. Do not use in the new signature or release without clearance.'
    if 'knife' in n.lower() and 'psylink' not in n.lower():return 'Replace','Short legacy blade accent. Ambiguous source trail and insufficient separation of arc, release and catch.'
    return 'Improve','Retain for current gameplay pending rights verification and a material-specific recording.'
rows=['# Existing audio audit','', 'Decisions concern intended playback. All original files remain on disk. Improve and Keep are creative judgments, not rights clearances. Assessments use source references, cue construction, selective listening and scene inspection.','', '| Existing file | Decision | Reason |','|---|---|---|']
for p in sorted((root/'Assets').rglob('*')):
    if p.suffix.lower() not in ('.wav','.mp3','.ogg','.aiff','.flac') or 'ControlAudio' in p.parts: continue
    status,why=assess(p)
    rows.append(f'| `{p.relative_to(root).as_posix()}` | {status} | {why} |')
for key,why in [('Control room beds','Air, machinery, distant events and a score were absent at menu load.'),('Back and start','Shared travel and click could not signal returning versus committing.'),('Flip and catch','The grip changes occur in the procedural arm pose.'),('Burner idle','A generic VFX loop did not track the held tool.'),('Surface and hazard cues','After review, separate grating, glass, concrete, jumps, drops, resets and thermal failures.'),('Settings family','After review, match sliders, toggles and invalid actions to shorter switch travel.')]:
    rows.append(f'| {key} | Missing | {why} |')
(lab/'Review/Legacy.md').write_text('\n'.join(rows)+'\n',encoding='utf8')
