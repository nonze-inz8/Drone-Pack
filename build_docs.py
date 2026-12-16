import os

WORK = r"C:\Users\MSI\Desktop\no-skills\AtlasShahed_work"
DOCS_DIR = os.path.join(WORK, "docs")
os.makedirs(DOCS_DIR, exist_ok=True)
OUT_HTML = os.path.join(DOCS_DIR, "NONZE_DRONE_pack_Documentation.html")

HERO_IMG = "../renders/shahed_check.png"

SVG_DELTA = """<svg viewBox="0 0 600 340" width="100%" height="100%" xmlns="http://www.w3.org/2000/svg">
  <rect width="600" height="340" fill="#0d1712"/>
  <g stroke="#5fe38a" stroke-width="2.5" fill="#2f7d4c" stroke-linejoin="round">
    <polygon points="85,170 215,152 440,56 490,56 490,148 530,158 530,182 490,192 490,284 440,284 215,188"/>
    <ellipse cx="330" cy="170" rx="185" ry="18" fill="#3a945c"/>
    <line x1="215" y1="152" x2="215" y2="188"/>
    <line x1="360" y1="154" x2="360" y2="186"/>
    <line x1="465" y1="149" x2="465" y2="191"/>
    <rect x="492" y="156" width="38" height="28" fill="#276940"/>
  </g>
</svg>"""

SVG_JET_CRUISE = """<svg viewBox="0 0 600 340" width="100%" height="100%" xmlns="http://www.w3.org/2000/svg">
  <rect width="600" height="340" fill="#0d1712"/>
  <g stroke="#5fe38a" stroke-width="2.5" fill="#2f7d4c" stroke-linejoin="round">
    <polygon points="275,152 335,44 375,44 345,152"/>
    <polygon points="275,188 335,296 375,296 345,188"/>
    <polygon points="460,156 505,112 530,112 505,156"/>
    <polygon points="460,184 505,228 530,228 505,184"/>
    <path d="M70,170 C70,150 110,144 150,144 L485,144 L525,156 L525,184 L485,196 L150,196 C110,196 70,190 70,170 Z" fill="#3a945c"/>
    <rect x="390" y="132" width="115" height="24" rx="8" fill="#46aa6b"/>
    <line x1="175" y1="144" x2="175" y2="196"/>
    <line x1="320" y1="144" x2="320" y2="196"/>
  </g>
</svg>"""

SVG_XWING = """<svg viewBox="0 0 600 340" width="100%" height="100%" xmlns="http://www.w3.org/2000/svg">
  <rect width="600" height="340" fill="#0d1712"/>
  <g stroke="#5fe38a" stroke-width="2.5" fill="#2f7d4c" stroke-linejoin="round">
    <polygon points="210,152 260,55 300,55 268,152"/>
    <polygon points="210,188 260,285 300,285 268,188"/>
    <polygon points="395,154 432,82 465,82 442,154"/>
    <polygon points="395,186 432,258 465,258 442,186"/>
    <path d="M90,170 C90,155 125,150 165,150 L495,152 L515,162 L515,178 L495,188 L165,190 C125,190 90,185 90,170 Z" fill="#3a945c"/>
    <rect x="520" y="122" width="10" height="96" rx="3" fill="#46aa6b"/>
    <circle cx="122" cy="170" r="6" fill="#0d1712"/>
  </g>
</svg>"""

SVG_QUAD = """<svg viewBox="0 0 600 340" width="100%" height="100%" xmlns="http://www.w3.org/2000/svg">
  <rect width="600" height="340" fill="#0d1712"/>
  <g stroke="#5fe38a" stroke-width="2.5" fill="#2f7d4c" stroke-linejoin="round">
    <line x1="185" y1="85" x2="415" y2="255" stroke-width="10"/>
    <line x1="185" y1="255" x2="415" y2="85" stroke-width="10"/>
    <circle cx="185" cy="85" r="46" fill="none" stroke-dasharray="10 6"/>
    <circle cx="415" cy="85" r="46" fill="none" stroke-dasharray="10 6"/>
    <circle cx="185" cy="255" r="46" fill="none" stroke-dasharray="10 6"/>
    <circle cx="415" cy="255" r="46" fill="none" stroke-dasharray="10 6"/>
    <rect x="235" y="142" width="130" height="56" rx="10" fill="#3a945c"/>
    <polygon points="95,170 155,152 245,158 245,182 155,188" fill="#46aa6b"/>
    <rect x="365" y="160" width="60" height="20" fill="#276940"/>
  </g>
</svg>"""

DRONE_PAGES = [
    ("FP-5 Flamingo", "Heavy long-range turbojet cruise drone",
     "Top-tier heavy cruise drone with RATO instant launch and dorsal turbojet propulsion. Designed for long-range precision strikes against fortified airbases, radar networks, and naval assets at 900 km/h with 250 m to 5000 m AUTO terrain-following cruise.",
     SVG_JET_CRUISE,
     [("Launch", "RATO instant stationary launch"), ("Cruise speed", "900 km/h (250 m/s)"), ("Auto cruise alt", "250 - 5000 m"),
      ("Warhead", "Heavy HE / AP (Yield 2.40, 980 direct)"), ("Guidance", "Manual / AUTO + INS + WHOT/BHOT"), ("Radar / Visibility", "RCS 2.20 / 9500 m"),
      ("Rack / Pickup", "1x Atlas/MSV ($22.0m)"), ("Round mass", "520 kg")]),
    ("Geran-5 Turbojet", "High-speed stealth turbojet cruise drone",
     "Sleek cylindrical stealth cruise drone powered by a dorsal turbojet. Requires an 85 km/h run-up launch from the vehicle, then accelerates to 680 km/h with 250 m to 6000 m AUTO cruise and strong armor-piercing terminal dive.",
     SVG_JET_CRUISE,
     [("Launch", "85 km/h run-up launch"), ("Cruise speed", "680 km/h (189 m/s)"), ("Auto cruise alt", "250 - 6000 m"),
      ("Warhead", "Heavy AP/HE (Yield 1.35, 680 direct)"), ("Guidance", "Manual / AUTO + INS + WHOT/BHOT"), ("Radar / Visibility", "RCS 1.80 / 8500 m"),
      ("Rack / Pickup", "2x ($18.0m) / 1x ($6.5m)"), ("Round mass", "280 kg")]),
    ("Shahed-238 Jet", "Jet-powered delta-wing loitering munition",
     "High-speed jet variant of the delta-wing Shahed airframe. Arms on trigger press and launches automatically at 80 km/h, cruising at 580 km/h with low-altitude 15 m terrain-following or high-altitude transit up to 5000 m.",
     SVG_DELTA,
     [("Launch", "80 km/h run-up launch"), ("Cruise speed", "580 km/h (161 m/s)"), ("Auto cruise alt", "15 - 5000 m"),
      ("Warhead", "HE-FRAG (Yield 0.85, 520 direct)"), ("Guidance", "Manual / AUTO + INS + WHOT/BHOT"), ("Radar / Visibility", "RCS 1.40 / 7500 m"),
      ("Rack / Pickup", "3x ($14.0m) / 1x ($5.0m)"), ("Round mass", "240 kg")]),
    ("Shahed-136 RATO", "Piston-engine loitering munition with RATO",
     "Long-endurance propeller delta-wing munition boosted off the rail by a solid rocket RATO motor. Launches from a standstill with 700 seconds of fuel, ideal for deep-strike loitering and salvo saturation.",
     SVG_DELTA,
     [("Launch", "RATO instant stationary launch"), ("Cruise speed", "220 km/h (61 m/s)"), ("Auto cruise alt", "15 - 4000 m"),
      ("Warhead", "HE-FRAG (Yield 0.72, 460 direct)"), ("Guidance", "Manual / AUTO + INS + WHOT/BHOT"), ("Radar / Visibility", "RCS 1.20 / 6500 m"),
      ("Rack / Pickup", "3x ($8.0m) / 1x ($3.0m)"), ("Round mass", "200 kg")]),
    ("FP-1 Strike UAV", "Long-range propeller strike UAV",
     "High-endurance pusher-prop strike UAV with RATO booster and stabilized EO/IR thermal optics. Offers 780 seconds of flight time and heavy warhead punch against armored columns and air defense sites.",
     SVG_JET_CRUISE,
     [("Launch", "RATO instant stationary launch"), ("Cruise speed", "210 km/h (58 m/s)"), ("Auto cruise alt", "15 - 4000 m"),
      ("Warhead", "HE-FRAG (Yield 0.85, 500 direct)"), ("Guidance", "Manual / AUTO + INS + WHOT/BHOT"), ("Radar / Visibility", "RCS 1.25 / 6800 m"),
      ("Rack / Pickup", "3x ($9.5m) / 1x ($3.4m)"), ("Round mass", "210 kg")]),
    ("Lancet-3 (ZALA 52)", "Tube-launched precision X-wing loitering munition",
     "Pneumatic tube-launched precision munition with eight folding X-wings that deploy in flight. High armor-piercing HEAT bonus (52x) and thermal optics make it lethal against MBTs, SPAA, and radar vehicles.",
     SVG_XWING,
     [("Launch", "Instant pneumatic tube launch"), ("Cruise speed", "215 km/h (60 m/s)"), ("Auto cruise alt", "15 - 2500 m"),
      ("Warhead", "HEAT (Yield 0.22, 480 direct, 52x AP)"), ("Guidance", "Manual / AUTO + INS + WHOT/BHOT"), ("Radar / Visibility", "RCS 0.80 / 4800 m"),
      ("Rack / Pickup", "18x ($18.0m) / 8x ($8.0m)"), ("Round mass", "50 kg")]),
    ("LUCAS UAV", "Low-cost electric combat delta UAV",
     "Compact electric catapult-launched delta drone carried 4x on heavy trucks and 2x on light pickups/UGVs. Fast, quiet, and inexpensive for tactical frontline strikes.",
     SVG_DELTA,
     [("Launch", "Instant pneumatic catapult"), ("Cruise speed", "260 km/h (72 m/s)"), ("Auto cruise alt", "15 - 3000 m"),
      ("Warhead", "HEAT/HE (Yield 0.28, 300 direct)"), ("Guidance", "Manual / AUTO (CCD optical)"), ("Radar / Visibility", "RCS 0.95 / 5500 m"),
      ("Rack / Pickup", "4x ($5.5m) / 2x ($1.8m)"), ("Round mass", "75 kg")]),
    ("Gerbera UAV", "Lightweight foam/composite attack UAV",
     "Economical composite flying-wing UAV requiring only a 55 km/h run-up launch. Useful for cheap reconnaissance, SAM baiting, and light vehicle strikes.",
     SVG_DELTA,
     [("Launch", "55 km/h run-up launch"), ("Cruise speed", "185 km/h (51 m/s)"), ("Auto cruise alt", "15 - 3000 m"),
      ("Warhead", "Light HE (Yield 0.16, 190 direct)"), ("Guidance", "Manual / AUTO (CCD optical)"), ("Radar / Visibility", "RCS 0.90 / 5500 m"),
      ("Rack / Pickup", "3x ($3.5m) / 1x ($1.2m)"), ("Round mass", "95 kg")]),
    ("FPV Quad RPG-7", "Agile strike quadcopter with PG-7V HEAT warhead",
     "Vertically launched multirotor strike drone armed with an RPG-7 HEAT warhead (60x armor-piercing bonus). Highest turn agility (1.85x) for hunting moving vehicles at close range.",
     SVG_QUAD,
     [("Launch", "Instant vertical liftoff"), ("Cruise speed", "150 km/h (42 m/s)"), ("Auto cruise alt", "15 - 1000 m"),
      ("Warhead", "PG-7V HEAT (Yield 0.12, 400 direct, 60x AP)"), ("Guidance", "Manual / AUTO (CCD optical)"), ("Radar / Visibility", "RCS 0.65 / 4200 m"),
      ("Rack / Pickup", "12x ($4.5m) / 2x ($0.8m)"), ("Round mass", "25 kg")]),
]

def rows_html(pairs):
    return "\n".join(f"<tr><td class='k'>{k}</td><td>{v}</td></tr>" for k, v in pairs)

pages = []

# Page 1: Cover
pages.append(f"""
<div class="page cover">
  <div class="cover-head">
    <h1>NONZE_DRONE_pack</h1>
    <div class="sub">Tactical loitering munitions &amp; FPV strike drones - launchers, controls and weapons documentation</div>
  </div>
  <div class="hero-wrap"><img src="{HERO_IMG}" alt="NONZE_DRONE_pack" /></div>
  <div class="footer"><span>NONZE_DRONE_pack 1.0.0 - Nuclear Option mod (BepInEx 5).</span><span>1</span></div>
</div>
""")

# Page 2: Contents and prices
price_rows = [
    ("FP-5 Flamingo", "Heavy long-range turbojet cruise drone (900 km/h, RATO)", "$22.0m (1x rack)"),
    ("Geran-5 Turbojet", "High-speed stealth turbojet cruise drone (680 km/h, 85 km/h run-up)", "$18.0m (2x rack) / $6.5m (1x pickup)"),
    ("Shahed-238 Jet", "Jet-powered delta-wing loitering munition (580 km/h, 80 km/h run-up)", "$14.0m (3x rack) / $5.0m (1x pickup)"),
    ("Shahed-136 RATO", "Piston-engine delta loitering munition with RATO booster", "$8.0m (3x rack) / $3.0m (1x pickup)"),
    ("FP-1 Strike UAV", "Long-range propeller strike UAV with RATO &amp; thermal EO/IR", "$9.5m (3x rack) / $3.4m (1x pickup)"),
    ("Lancet-3 (ZALA 52)", "Tube-launched folding X-wing precision munition, HEAT warhead", "$18.0m (18-tube) / $8.0m (8-tube)"),
    ("LUCAS UAV", "Low-cost electric combat delta UAV, pneumatic catapult", "$5.5m (4x rack) / $1.8m (2x pickup)"),
    ("Gerbera UAV", "Lightweight foam/composite attack UAV (185 km/h, 55 km/h run-up)", "$3.5m (3x rack) / $1.2m (1x pickup)"),
    ("FPV Quad RPG-7", "Agile strike quadcopter with PG-7V HEAT warhead, vertical launch", "$4.5m (12-pad) / $0.8m (2-pad)"),
]
pr_html = "\n".join(f"<tr><td><strong>{a}</strong></td><td>{b}</td><td>{c}</td></tr>" for a, b, c in price_rows)
pages.append(f"""
<div class="page">
  <h2>Contents and prices</h2>
  <table class="full-table">
    <thead><tr><th>Drone</th><th>Role</th><th>Price</th></tr></thead>
    <tbody>{pr_html}</tbody>
  </table>
  <p class="note">Pages: 3 ground platforms &amp; launchers - 4 operation, HUD &amp; EW jamming - 5 to 13 individual drone specifications. <strong>Soft dependency:</strong> works with Atlas 8x8 alone, KAR alone, or both together.</p>
  <div class="footer"><span>NONZE_DRONE_pack 1.0.0 - Nuclear Option mod (BepInEx 5).</span><span>2</span></div>
</div>
""")

# Page 3: Ground platforms & launchers
pages.append(f"""
<div class="page">
  <div class="two-col">
    <div class="left-vis"><img src="{HERO_IMG}" alt="Launcher racks" /></div>
    <div class="right-info">
      <h2>Ground platforms &amp; launchers</h2>
      <div class="sub">Atlas 8x8 &amp; KAR ground vehicles</div>
      <h4>COMPATIBILITY</h4>
      <p>NONZE_DRONE_pack uses a soft dependency on Atlas 8x8 and KAR Ground Vehicles. You can run it with only Atlas 8x8, only KAR, or both installed simultaneously.</p>
      <h4>SUPPORTED PLATFORMS</h4>
      <table class="kv-table">
        {rows_html([
            ("Atlas 8x8 MCV", "Mission module: full 9-drone lineup (up to 18x Lancet / 12x FPV / 1x FP-5)"),
            ("KAR MSV Truck", "Cargo slot: full 9-drone lineup matching Atlas 8x8 heavy racks"),
            ("KAR LCV25", "Truck bed: 1x Shahed/Geran-5/FP-1/Gerbera, 2x LUCAS/FPV, 8x Lancet"),
            ("KAR LCV45", "Roof mount: 1x Shahed/Geran-5/FP-1/Gerbera, 2x LUCAS/FPV, 8x Lancet"),
            ("KAR UGV1", "Main turret: 2x LUCAS, 2x FPV Quad, 8x Lancet-3"),
            ("AI Loadouts", "AI vehicles can equip &amp; deploy Shahed-238, Shahed-136, Lancet, FPV"),
        ])}
      </table>
      <h4>BASE REARMING</h4>
      <p>Park and stop near any friendly airbase or rearming point to automatically refill depleted launchers with a live countdown bar (default 25 s).</p>
    </div>
  </div>
  <div class="footer"><span>NONZE_DRONE_pack 1.0.0 - Nuclear Option mod (BepInEx 5).</span><span>3</span></div>
</div>
""")

# Page 4: Operation & Controls
pages.append(f"""
<div class="page">
  <div class="two-col">
    <div class="left-info">
      <h2>Operation, HUD &amp; EW Jamming</h2>
      <div class="sub">Launch sequence, flight modes &amp; tactical map</div>
      <table class="kv-table">
        {rows_html([
            ("Fire (Instant)", "RATO / pneumatic / vertical drones launch immediately"),
            ("Fire (Run-up)", "Arms launcher; accelerate to 55-85 km/h to auto-launch"),
            ("Hold Left Alt", "Unlock cursor to click SALVO (1..N), UNIT CONTROL, or targets"),
            ("LMB on screen", "Steer drone toward clicked ground or sky point (MANUAL)"),
            ("Hold RMB / Wheel", "Free-look camera orbit / optical &amp; 3rd-person zoom"),
            ("AUTO + Alt Slider", "Terrain-following cruise (15-6000 m), go-around &amp; pop-up dive"),
            ("CCD / WHOT / BHOT", "Thermal EO/IR sensor modes + live Target Monitor PIP"),
            ("Map Icon Click", "Click any drone icon on DynamicMap to control or spectate"),
        ])}
      </table>
    </div>
    <div class="right-info">
      <h4>SALVO &amp; TARGET HANDOFF</h4>
      <p>Select 1 to N drones on the SALVO bar before firing. Pre-designated targets from the tactical map are automatically distributed across launched drones. After launch, the truck brakes smoothly to a stop.</p>
      <h4>AIR DEFENSE &amp; EW JAMMING</h4>
      <p>All drones carry realistic RCS and visibility ranges so enemy SAMs and SHORAD intercept them. Enemy RADOME / EW jammers degrade video feed to snow and <strong>NO SIGNAL</strong>: low-cost drones lose link and crash, while INS/thermal drones press on with slight terminal drift.</p>
      <h4>SPECTATOR &amp; EJECT</h4>
      <p>Ejecting cleanly exits drone control. Opening the tactical map lets you click any airborne drone icon (even after ejecting) to enter Nuclear Option's native orbit spectator camera.</p>
    </div>
  </div>
  <div class="footer"><span>NONZE_DRONE_pack 1.0.0 - Nuclear Option mod (BepInEx 5).</span><span>4</span></div>
</div>
""")

# Pages 5-13: 9 Drones
for idx, (name, role, purpose, svg, specs) in enumerate(DRONE_PAGES, start=5):
    pages.append(f"""
<div class="page">
  <div class="two-col">
    <div class="left-svg">{svg}</div>
    <div class="right-info">
      <h2>{name}</h2>
      <div class="sub">{role}</div>
      <h4>PURPOSE</h4>
      <p>{purpose}</p>
      <h4>CHARACTERISTICS</h4>
      <table class="kv-table">{rows_html(specs)}</table>
    </div>
  </div>
  <div class="footer"><span>NONZE_DRONE_pack 1.0.0 - Nuclear Option mod (BepInEx 5).</span><span>{idx}</span></div>
</div>
""")

html = f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<title>NONZE_DRONE_pack 1.0.0 Documentation</title>
<style>
  @page {{ size: A4 landscape; margin: 0; }}
  * {{ box-sizing: border-box; }}
  body {{ margin: 0; font-family: "Segoe UI", Arial, sans-serif; color: #1b2228; background: #fff; }}
  .page {{ width: 297mm; height: 210mm; padding: 16mm 18mm 18mm 18mm; position: relative; page-break-after: always; overflow: hidden; }}
  .page:last-child {{ page-break-after: auto; }}
  h1 {{ font-size: 32pt; margin: 0 0 4px 0; letter-spacing: 0.5px; color: #111; }}
  h2 {{ font-size: 20pt; margin: 0 0 4px 0; color: #111; }}
  h4 {{ font-size: 9.5pt; margin: 14px 0 5px 0; color: #3d5a73; letter-spacing: 0.6px; }}
  .sub {{ font-size: 11.5pt; color: #3b698a; margin-bottom: 14px; }}
  p {{ font-size: 10pt; line-height: 1.45; margin: 0 0 8px 0; color: #262e35; }}
  .note {{ font-size: 9.2pt; color: #475460; margin-top: 12px; }}
  .cover-head {{ margin-bottom: 10mm; }}
  .hero-wrap {{ width: 100%; height: 136mm; overflow: hidden; border: 1px solid #d7dfe6; background: #0f171e; display: flex; align-items: center; justify-content: center; }}
  .hero-wrap img {{ width: 100%; height: 100%; object-fit: cover; }}
  .two-col {{ display: flex; gap: 14mm; height: 164mm; align-items: flex-start; }}
  .left-vis {{ flex: 1.35; height: 140mm; border: 1px solid #d7dfe6; overflow: hidden; background: #0d1712; }}
  .left-vis img {{ width: 100%; height: 100%; object-fit: cover; }}
  .left-svg {{ flex: 1.35; height: 138mm; border: 1px solid #1d3528; background: #0d1712; display: flex; align-items: center; justify-content: center; }}
  .left-info {{ flex: 1.05; }}
  .right-info {{ flex: 1.0; }}
  .full-table {{ width: 100%; border-collapse: collapse; font-size: 9.5pt; margin-top: 6px; }}
  .full-table th {{ text-align: left; padding: 7px 8px; border-bottom: 1.5px solid #222; color: #111; font-weight: 600; }}
  .full-table td {{ padding: 6.5px 8px; border-bottom: 1px solid #dce2e8; }}
  .kv-table {{ width: 100%; border-collapse: collapse; font-size: 9.5pt; }}
  .kv-table td {{ padding: 5.5px 4px; border-bottom: 1px solid #dce2e8; vertical-align: top; }}
  .kv-table td.k {{ width: 38%; color: #43505c; font-weight: 600; }}
  .footer {{ position: absolute; left: 18mm; right: 18mm; bottom: 8mm; border-top: 1px solid #cfd6dd; padding-top: 4px; display: flex; justify-content: space-between; font-size: 8.5pt; color: #5b6670; }}
</style>
</head>
<body>
{''.join(pages)}
</body>
</html>
"""

with open(OUT_HTML, "w", encoding="utf-8") as f:
    f.write(html)
print("Wrote", OUT_HTML)
