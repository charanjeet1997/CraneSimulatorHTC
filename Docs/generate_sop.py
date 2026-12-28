"""Generates the VR Crane Simulator Standard Operating Procedure PDF.

Run with Python 3 and reportlab installed. The PDF is written next to this script.
Edit the CONTENT sections below and re-run to issue a new revision
(remember to update REVISION and EFFECTIVE_DATE).
"""
import os
from datetime import date

from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import mm
from reportlab.platypus import (BaseDocTemplate, Frame, KeepTogether, ListFlowable, ListItem, NextPageTemplate,
                                CondPageBreak, PageBreak, PageTemplate, Paragraph, Spacer, Table, TableStyle)

# ------------------------------------------------------------------ document identity
PRODUCT = "VR Crane Simulator"
TITLE = "VR Crane Simulator"
SUBTITLE = "Standard Operating Procedure for running, using and maintaining the VR crane training app"
DOC_NO = "VRCS-SOP-001"
REVISION = "1.0"
EFFECTIVE_DATE = date(2026, 12, 18).strftime("%d %B %Y")
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "VR_Crane_Simulator_SOP.pdf")

# ------------------------------------------------------------------ look
NAVY = colors.HexColor("#14284B")
NAVY_LIGHT = colors.HexColor("#E8EDF5")
ZEBRA = colors.HexColor("#F4F6FA")
GRID = colors.HexColor("#C5CEDC")
NOTE_BG = colors.HexColor("#FFF4D6")
NOTE_EDGE = colors.HexColor("#E0A100")
WARN_BG = colors.HexColor("#FDE7E7")
WARN_EDGE = colors.HexColor("#C62828")
GREY = colors.HexColor("#5A6472")

PAGE_W, PAGE_H = A4
MARGIN = 18 * mm
CONTENT_W = PAGE_W - 2 * MARGIN

body = ParagraphStyle("body", fontName="Helvetica", fontSize=9.6, leading=13.2, spaceAfter=4, alignment=TA_LEFT)
small = ParagraphStyle("small", parent=body, fontSize=8.6, leading=11.4, spaceAfter=0)
cell = ParagraphStyle("cell", parent=body, fontSize=8.6, leading=11.2, spaceAfter=0)
cell_head = ParagraphStyle("cellh", parent=cell, fontName="Helvetica-Bold", textColor=colors.white)
h1 = ParagraphStyle("h1", fontName="Helvetica-Bold", fontSize=15, leading=19, textColor=NAVY, spaceBefore=4, spaceAfter=8, keepWithNext=1)
h2 = ParagraphStyle("h2", fontName="Helvetica-Bold", fontSize=11.5, leading=15, textColor=NAVY, spaceBefore=8, spaceAfter=4, keepWithNext=1)
lead = ParagraphStyle("lead", parent=body, keepWithNext=1)
note_style = ParagraphStyle("note", parent=body, fontSize=9.2, leading=12.6, spaceAfter=0)


# ------------------------------------------------------------------ helpers
def P(text, style=body):
    return Paragraph(text, style)


def H1(text):
    return Paragraph(text, h1)


def H2(text):
    return Paragraph(text, h2)


def steps(items, start=1):
    return ListFlowable([ListItem(P(t), leftIndent=14, value=i) for i, t in enumerate(items, start)],
                        bulletType="1", start=start, leftIndent=16, bulletFontName="Helvetica-Bold",
                        bulletFontSize=9.6, spaceAfter=6)


def bullets(items):
    return ListFlowable([ListItem(P(t), leftIndent=12) for t in items], bulletType="bullet", start="\u2022",
                        leftIndent=14, bulletFontSize=9, spaceAfter=6)


def table(rows, widths, head=True):
    """rows: list of lists of strings. widths: fractions of the content width."""
    data = []
    for r, row in enumerate(rows):
        st = cell_head if (head and r == 0) else cell
        data.append([Paragraph(str(c), st) for c in row])
    t = Table(data, colWidths=[w * CONTENT_W for w in widths], repeatRows=1 if head else 0, hAlign="LEFT")
    style = [
        ("GRID", (0, 0), (-1, -1), 0.4, GRID),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 3.5), ("BOTTOMPADDING", (0, 0), (-1, -1), 3.5),
    ]
    if head:
        style.append(("BACKGROUND", (0, 0), (-1, 0), NAVY))
    for i in range(1 if head else 0, len(rows)):
        if (i % 2 == 0) == head:
            style.append(("BACKGROUND", (0, i), (-1, i), ZEBRA))
    t.setStyle(TableStyle(style))
    return KeepTogether([t, Spacer(1, 6)]) if len(rows) <= 8 else [t, Spacer(1, 6)]


def note(text, kind="note"):
    bg, edge, label = (NOTE_BG, NOTE_EDGE, "NOTE") if kind == "note" else (WARN_BG, WARN_EDGE, "WARNING")
    t = Table([[Paragraph(f"<b>{label}</b>&nbsp;&nbsp;{text}", note_style)]], colWidths=[CONTENT_W])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), bg),
        ("LINEBEFORE", (0, 0), (0, -1), 4, edge),
        ("BOX", (0, 0), (-1, -1), 0.4, edge),
        ("LEFTPADDING", (0, 0), (-1, -1), 9), ("RIGHTPADDING", (0, 0), (-1, -1), 8),
        ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
    ]))
    return KeepTogether([Spacer(1, 2), t, Spacer(1, 8)])


# ------------------------------------------------------------------ page decoration
def draw_cover(c, doc):
    c.saveState()
    band_h = 105 * mm
    c.setFillColor(NAVY)
    c.rect(0, PAGE_H - band_h, PAGE_W, band_h, stroke=0, fill=1)
    c.setFillColor(colors.HexColor("#F2B233"))
    c.rect(0, PAGE_H - band_h - 3 * mm, PAGE_W, 3 * mm, stroke=0, fill=1)
    c.setFillColor(colors.HexColor("#A9B8D0"))
    c.setFont("Helvetica-Bold", 11)
    c.drawString(MARGIN, PAGE_H - 30 * mm, "STANDARD OPERATING PROCEDURE")
    c.setFillColor(colors.white)
    c.setFont("Helvetica-Bold", 30)
    c.drawString(MARGIN, PAGE_H - 52 * mm, TITLE)
    c.setFont("Helvetica", 12.5)
    c.drawString(MARGIN, PAGE_H - 64 * mm, SUBTITLE)
    c.setFillColor(colors.HexColor("#A9B8D0"))
    c.setFont("Helvetica", 10)
    c.drawString(MARGIN, PAGE_H - 92 * mm, f"{DOC_NO}   |   Revision {REVISION}   |   Effective {EFFECTIVE_DATE}")
    footer(c)
    c.restoreState()


def footer(c):
    c.setStrokeColor(GRID)
    c.setLineWidth(0.5)
    c.line(MARGIN, 14 * mm, PAGE_W - MARGIN, 14 * mm)
    c.setFillColor(GREY)
    c.setFont("Helvetica", 8)
    c.drawString(MARGIN, 9.5 * mm, "Controlled document. Printed copies are uncontrolled.")
    c.drawRightString(PAGE_W - MARGIN, 9.5 * mm, f"Page {c.getPageNumber()}")


def draw_body(c, doc):
    c.saveState()
    bar_h = 11 * mm
    c.setFillColor(NAVY)
    c.rect(0, PAGE_H - bar_h, PAGE_W, bar_h, stroke=0, fill=1)
    c.setFillColor(colors.white)
    c.setFont("Helvetica-Bold", 9.5)
    c.drawString(MARGIN, PAGE_H - 7.2 * mm, PRODUCT)
    c.setFont("Helvetica", 8.5)
    c.drawRightString(PAGE_W - MARGIN, PAGE_H - 7.2 * mm,
                      f"Standard Operating Procedure  |  {DOC_NO}  |  Rev {REVISION}")
    footer(c)
    c.restoreState()


# ------------------------------------------------------------------ content
def cover_story():
    s = [Spacer(1, 100 * mm)]
    info = [
        ["Document number", DOC_NO],
        ["Revision", REVISION],
        ["Effective date", EFFECTIVE_DATE],
        ["Applies to", "VR Crane Simulator training app: Ship-to-Shore (STS) and Rubber-Tyred Gantry (RTG) "
                       "crane scenarios on HTC VIVE standalone VR headsets"],
        ["Readers", "Trainers, facilitators and operators who run sessions; the technical team who installs "
                    "and maintains the app"],
    ]
    t = Table([[P(f"<b>{a}</b>", cell), P(b, cell)] for a, b in info], colWidths=[0.27 * CONTENT_W, 0.73 * CONTENT_W],
              hAlign="LEFT")
    t.setStyle(TableStyle([
        ("GRID", (0, 0), (-1, -1), 0.4, GRID),
        ("BACKGROUND", (0, 0), (0, -1), NAVY_LIGHT),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
        ("LEFTPADDING", (0, 0), (-1, -1), 6),
    ]))
    s += [t, Spacer(1, 10 * mm)]
    s.append(P("<b>Contents</b>", h2))
    s.append(P("1 Purpose &nbsp;·&nbsp; 2 Scope &nbsp;·&nbsp; 3 Roles &nbsp;·&nbsp; 4 Equipment and software &nbsp;·&nbsp; "
               "5 Safety rules &nbsp;·&nbsp; 6 Before the session &nbsp;·&nbsp; 7 Running a session &nbsp;·&nbsp; "
               "8 Content and standards &nbsp;·&nbsp; 9 Troubleshooting &nbsp;·&nbsp; "
               "10 Installing and updating &nbsp;·&nbsp; 11 Known limitations",
               small))
    return s


def section_1_to_4():
    s = [H1("1  Purpose")]
    s.append(P("This procedure tells you how to run safe, consistent training sessions with VR Crane Simulator, a virtual "
               "reality container crane simulator. It also tells the technical team how to install and update "
               "the app."))
    s.append(P("VR Crane Simulator is a training and familiarisation tool. Its scoring uses a <b>prototype rubric</b>. "
               "A result in the app is <b>not</b> an operator licence or certification."))

    s.append(H1("2  Scope"))
    s.append(bullets([
        "Two crane types: <b>STS</b> (Ship-to-Shore, moving containers from a vessel to trucks) and <b>RTG</b> "
        "(Rubber-Tyred Gantry, moving and stacking containers in the yard).",
        "Three experiences: <b>Explore</b>, <b>Guided Training</b> (called Learn on the cabin display) and "
        "<b>Operator Assessment</b>.",
        "Four scenarios: STS-01, STS-02, RTG-01 and RTG-02.",
        "Not in scope: real crane operation, real crane certification, and the headset maker's own setup steps.",
    ]))

    s.append(H1("3  Roles and responsibilities"))
    s.append(table([
        ["Role", "Responsibilities"],
        ["Trainer / facilitator", "Prepares the room and equipment. Briefs and supervises the trainee for the whole "
                                  "session. Chooses crane, experience and scenario. Watches for discomfort and stops "
                                  "the session if needed. Cleans the equipment after use."],
        ["Trainee / operator", "Follows the briefing and the in-app prompts. Stays seated. Tells the facilitator at "
                               "once about any discomfort. Removes the headset when told to."],
        ["Technical team", "Installs and updates the app. Keeps headsets charged, updated and clean. Fixes faults that facilitators "
                           "cannot solve. Keeps this SOP up to date."],
    ], [0.24, 0.76]))

    s.append(H1("4  Equipment and software"))
    s.append(table([
        ["Item", "Requirement"],
        ["VR headset", "HTC VIVE standalone headset that supports the VIVE Focus 3 controllers (the app is built "
                       "for the HTC VIVE OpenXR runtime). Fully charged."],
        ["Controllers", "Two handheld controllers, paired and charged. The crane sticks need both controllers. "
                        "Hand tracking alone cannot drive the crane."],
        ["Chair", "Stable chair <b>without wheels and without swivel</b>. The app places the trainee in a seated "
                  "crane cabin."],
        ["Play area", "Clear space around the chair, at least an arm's reach in every direction (see section 5)."],
        ["App", "VR Crane Simulator installed on the headset by the technical team."],
        ["Hygiene supplies", "Non-alcohol cleaning wipes suitable for headsets, disposable face covers if available."],
        ["Optional", "A screen showing the headset view (casting), so the facilitator can see what the trainee sees."],
    ], [0.22, 0.78]))
    return s


def section_5():
    s = [H1("5  Safety rules")]
    s.append(note("A trainee in a headset cannot see the real room. A facilitator must be present and watching "
                  "for the whole session.", "warn"))
    s.append(table([
        ["Topic", "Rule"],
        ["Supervision", "Never leave a trainee alone in the headset. One facilitator per active headset."],
        ["Play area", "Clear at least 1 metre around the chair. Remove bags, cables, drinks and trip hazards. Keep "
                      "walls, desks and other people out of arm's reach."],
        ["Seated use", "The trainee stays seated for the whole session. The cabin view is set for a seated eye "
                       "height. Use a fixed, non-swivel chair."],
        ["Fitness to take part", "Do not start if the trainee feels unwell, is very tired, has had alcohol, or has "
                                 "a history of seizures, severe motion sickness, or an inner-ear or eye problem, "
                                 "unless they have medical clearance."],
        ["Motion sickness", "The cabin moves with the trolley and gantry. Ask the trainee to tell you at once about "
                            "nausea, dizziness, sweating, headache or eye strain. Stop straight away if any of these "
                            "appear. Let them sit without the headset until they feel normal. Do not let them drive "
                            "or operate machinery until fully recovered."],
        ["Breaks", "Limit time in the headset to about 20 to 30 minutes, then take a break of at least 10 minutes. "
                   "First-time users should start with shorter sessions."],
        ["Hygiene", "Wipe the face cushion, headset and controllers before and after each trainee. Use a disposable "
                    "face cover if available. Do not share a headset with anyone with an eye infection."],
        ["Eyesight", "Glasses may be worn if they fit inside the headset. Adjust the lens distance and the head strap "
                     "so the image is sharp and the headset is firm but comfortable."],
        ["Simulator is not real", "Habits learnt here do not replace real crane training. The app's E-stop and "
                                  "safety locks are simulations, not real safety systems."],
    ], [0.22, 0.78]))
    return s


def section_6():
    s = [H1("6  Before the session")]
    s.append(H2("6.1  Prepare the room and equipment"))
    s.append(steps([
        "Check the headset and both controllers are charged.",
        "Clear the play area and place the fixed chair in the middle.",
        "Clean the headset, face cushion and controllers.",
        "Turn on the headset and both controllers. Check both controllers are tracked (they appear in the headset view).",
        "Open VR Crane Simulator (shown as VR PORT OPS on its menu). The lobby opens with the port overlook and the main menu.",
        "Optional: start casting the headset view to a screen.",
    ]))
    s.append(H2("6.2  Brief the trainee"))
    s.append(steps([
        "Explain the purpose of the session and that results use a prototype rubric, not a certification.",
        "Run through the safety rules in section 5, especially: stay seated, and say at once if you feel unwell.",
        "Explain that they can stop at any time by saying so or by lifting the headset.",
        "Help the trainee sit down, put on the headset, adjust the strap and lens distance, then hand over the controllers.",
    ]))
    s.append(H2("6.3  Controller introduction (How to play)"))
    s.append(P("The app has a short hands-on guide of nine pages (about one minute). Each page asks for one action, "
               "for example pushing the left stick forward or pressing A. It shows a live meter and moves on by "
               "itself when the action is done."))
    s.append(note("The guide opens by itself only the very first time the app runs on a headset. For every new "
                  "trainee, press <b>HOW TO PLAY</b> in the lobby to open it again."))
    s.append(steps([
        "In the lobby, press <b>HOW TO PLAY</b>.",
        "Let the trainee follow each page. <b>NEXT</b> moves on (or skips a step). <b>BACK</b> returns to the "
        "previous page. <b>SKIP</b> closes the guide.",
        "On the last page, press <b>LET'S GO</b> to return to the main menu.",
    ]))
    return s


def section_7():
    s = [H1("7  Running a session")]
    s.append(H2("7.1  Choose the session in the lobby"))
    s.append(P("Buttons are pressed by pointing a controller at them and pulling the <b>trigger</b>."))
    s.append(steps([
        "Under <b>SELECT CRANE</b>, choose <b>STS</b> (Ship-to-Shore) or <b>RTG</b> (Rubber-Tyred Gantry).",
        "Under <b>EXPERIENCE</b>, choose <b>Explore</b>, <b>Guided Training</b> or <b>Operator Assessment</b>.",
        "Under <b>SCENARIO</b>, choose <b>01</b> or <b>02</b>. Scenario 02 cannot be chosen in Explore.",
        "Read the summary line to check the crane, scenario and mode.",
        "Press <b>START</b>. The crane cabin loads.",
    ]))
    s.append(P("<b>Quick Start</b> skips these choices. It starts the STS crane, scenario 01, in Explore."))
    s.append(table([
        ["Experience", "What the trainee gets", "Use it for"],
        ["Explore", "Simple prompts, flashing controls, a pointing arrow, corner markers on the container and the "
                    "target, plain-language status messages. Strongest load-swing damping. Scenario 01 only.",
         "First taste, visitors, demonstrations. Not an operator qualification."],
        ["Guided Training", "Step-by-step guidance with highlights and markers, a pre-start checklist, detailed "
                            "explanations, mild load-swing damping. Retries allowed.", "Learning the full procedure."],
        ["Operator Assessment", "Assistance off: no highlights, arrows, markers, hints or swing damping. Only the "
                                "work order is shown. The safety gates apply.",
         "Checking performance after training."],
    ], [0.2, 0.52, 0.28]))

    s.append(H2("7.2  Start the crane"))
    s.append(P("The trainee sits in the cabin. Displays and buttons are on the desks in front of them. A prompt "
               "panel in front shows the current step."))
    s.append(steps([
        "Press <b>ACK</b> to accept the briefing step. In Guided Training, work through the four checklist steps, "
        "pressing <b>ACK</b> after each: inspect the work zone, check equipment status, review the hand controls, "
        "confirm the work order.",
        "Press the green <b>CONTROL ON</b> button on the left desk. Until this is done the crane will not move or "
        "lock, and the displays show DRIVES OFF.",
        "Follow the job steps in 7.3.",
    ]))
    s.append(note("Pressing <b>CONTROL ON</b> again switches the drives off. The E-stop still works when the drives are off."))

    s.append(H2("7.3  During the session: one container job"))
    s.append(P("Each scenario is a list of container jobs done in order. Each job follows the same steps. "
               "In Explore and Guided Training the prompt panel shows each step; in Assessment the trainee must "
               "know them."))
    s.append(steps([
        "<b>Position.</b> Use the left stick to move the spreader (the container lifting frame) over the job "
        "container. The display shows ALIGNED when close enough.",
        "<b>Lower.</b> Pull the right stick back to lower the spreader slowly onto the container. Stop when the "
        "display shows LANDED.",
        "<b>Lock.</b> Press <b>LOCK</b> (or A / X). Wait until all four twistlock lights are green (LOCKS 4/4). "
        "Locking takes about one second.",
        "<b>Hoist.</b> Push the right stick forward to lift the container clear (Guided Training asks for 5 metres).",
        "<b>Travel.</b> Use the left stick (and on RTG the right stick sideways for the gantry) to carry the "
        "container over the target. Slow down early so the load stops swinging.",
        "<b>Set down.</b> Pull the right stick back slowly until the container rests. The display shows LOAD "
        "SUPPORTED - UNLOCK PERMITTED.",
        "<b>Unlock.</b> Press <b>UNLOCK</b> (or B / Y). The twistlocks release.",
        "<b>Clear.</b> Push the right stick forward to lift the empty spreader at least 2.5 metres above the "
        "container. On STS the truck then drives away.",
        "The job completes a few seconds later and the next job starts. After the last job the results panel opens.",
    ]))
    s.append(note("Never press UNLOCK while the container is hanging. The app allows it: the container falls, the "
                  "crane goes into emergency stop and the session ends as <b>NOT PASSED</b>.", "warn"))
    s.append(P("If the container is set down in the wrong place, too far off the slot, or turned too far, the "
               "placement is not accepted. The trainee must lock, lift and place it again."))

    s.append(H2("7.4  Emergency stop"))
    s.append(steps([
        "To stop all crane motion: press the red <b>E-STOP</b> button, or hold <b>both grip buttons</b> and pull "
        "the <b>right trigger</b>.",
        "The displays show E-STOP ACTIVE and an alarm sounds. All motion, lock and unlock are blocked.",
        "To reset: let go of both sticks and any grabbed joystick so all controls are in the middle.",
        "Press <b>RESET</b> on the console. Reset only works when all controls are in the middle.",
        "The session carries on from where it stopped.",
    ]))
    s.append(note("Each E-stop lowers the safety score. Use it when it is needed; brief trainees "
                  "that it is part of the assessment."))

    s.append(H2("7.5  Controls reference"))
    s.append(table([
        ["Control", "Action in the crane"],
        ["Left stick forward / back", "Trolley out / in (towards the sea or the land on STS)"],
        ["Right stick forward / back", "Hoist up / down"],
        ["Right stick left / right", "Gantry travel (the whole crane moves along its track)"],
        ["A or X button", "Lock the twistlocks (same as the LOCK button)"],
        ["B or Y button", "Unlock the twistlocks (same as the UNLOCK button)"],
        ["Both grips + right trigger", "Emergency stop"],
        ["Point + trigger", "Press any menu or console button. Buttons can also be pressed with the hand."],
        ["Grip on a seat joystick", "Grab the cabin joystick and push or pull the hand (about 10 cm for full "
                                    "speed). Releasing it springs back to centre."],
        ["ACK", "Accept the current briefing or checklist step"],
        ["CONTROL ON", "Switch the crane drives on (press again to switch off)"],
        ["LOCK / UNLOCK", "Lock or release the container"],
        ["E-STOP / RESET", "Stop all motion / clear the stop (controls must be centred)"],
        ["Display page buttons", "Switch the cabin display between hoist, trolley and spreader pages"],
        ["EXIT TO LOBBY", "Leave the session and return to the lobby (an unfinished session ends as ABANDONED)"],
    ], [0.3, 0.7]))
    s.append(CondPageBreak(70 * mm))
    s.append(H2("Cabin displays and lights"))
    s.append(table([
        ["Cabin display / light", "Meaning"],
        ["SPREADER: OPEN", "Not over a container"],
        ["SPREADER: ALIGNED", "Over the container, ready to lower"],
        ["SPREADER: LANDED", "Resting on the container, ready to lock"],
        ["TWISTLOCKS ENGAGING / RELEASING", "Locks are moving; hoisting and trolley travel are blocked"],
        ["LOCKS ENGAGED / LOADED", "Container locked / container lifted"],
        ["LOAD SUPPORTED - UNLOCK PERMITTED", "Container is resting; safe to unlock"],
        ["Four twistlock lights", "Grey = open, amber = moving, green = locked"],
        ["SWAY reading turns amber", "Load swing is too high; slow down and let it settle"],
        ["SPREADER CAM", "Camera view looking down from the spreader"],
        ["Footer: No controller input detected", "A controller is off or not tracked"],
    ], [0.38, 0.62]))

    s.append(H2("7.6  End the session"))
    s.append(steps([
        "When the last job is done, the results panel opens in the cabin. Let the trainee read it.",
        "Press <b>RETRY SCENARIO</b> to run the same scenario again, or <b>RETURN TO LOBBY</b> to choose another.",
        "To finish, help the trainee remove the headset, take the controllers and give the debrief (use the coaching "
        "tips on the results panel).",
        "Ask how the trainee feels. Do not let them leave while they feel dizzy or sick.",
        "Clean the headset and controllers. Put the equipment on charge.",
    ]))
    s.append(note("Pressing EXIT TO LOBBY or RETRY during a session ends it early. It ends as <b>ABANDONED</b>, "
                  "which never counts as a valid result."))
    return s


def section_8():
    s = [H1("8  Content and standards")]
    s.append(H2("8.1  Scenarios"))
    s.append(table([
        ["Scenario", "Crane", "Title", "Jobs", "Experiences", "Reference time"],
        ["STS-01", "STS", "Two containers: ship to trucks", "2", "Explore, Guided Training, Assessment", "8 min"],
        ["STS-02", "STS", "Three-container unloading", "3", "Guided Training, Assessment", "9 min"],
        ["RTG-01", "RTG", "Truck to open yard slot", "1", "Explore, Guided Training, Assessment", "4 min"],
        ["RTG-02", "RTG", "Container stacking", "2", "Guided Training, Assessment", "7 min"],
    ], [0.11, 0.08, 0.3, 0.07, 0.29, 0.15]))
    s.append(P("The reference time is used for the efficiency score. It is not a time limit; sessions have no time limit."))

    s.append(H2("8.2  Guided Training steps"))
    s.append(P("Done once per session: briefing, inspect the work zone, check equipment status, review the hand "
               "controls, confirm the work order, CONTROL ON."))
    s.append(P("Done for each container: position over the container, lower onto it, lock, hoist 5 metres, travel "
               "over the target, set down, unlock, hoist the spreader 2.5 metres clear, wait for the truck to leave."))

    s.append(H2("8.3  Crane limits (simulation values)"))
    s.append(table([
        ["Setting", "STS crane", "RTG crane"],
        ["Hoist top speed", "1.5 metres per second", "1.0 metre per second"],
        ["Trolley top speed", "3.0 metres per second", "1.2 metres per second"],
        ["Gantry top speed", "0.8 metres per second", "1.0 metre per second"],
        ["Gantry while a load hangs or the spreader is landed", "Blocked", "Allowed"],
        ["Trolley and gantry with an empty spreader", "Blocked below about 12 metres", "Blocked below about 7.5 metres"],
        ["High-swing warning", "Above 3.5 degrees", "Above 3 degrees"],
        ["Alignment needed to lock", "Within 15 cm and 3 degrees", "Within 15 cm and 3 degrees"],
    ], [0.42, 0.29, 0.29]))
    s.append(note("These values are placeholders set by the developers. They have not been checked against a real crane."))

    s.append(H2("8.4  Safety locks (interlocks)"))
    s.append(P("The app blocks unsafe commands and shows the reason on the display. Each blocked attempt "
               "lowers the safety score."))
    s.append(table([
        ["Message on display", "What blocks it / what to do"],
        ["CONTROL OFF - press CONTROL ON first", "Drives are off. Press CONTROL ON."],
        ["E-STOP ACTIVE - reset required before any motion", "Centre the controls, press RESET."],
        ["CANNOT LOCK - spreader not aligned over container", "Move the spreader over the container."],
        ["CANNOT LOCK - lower spreader onto container", "Lower until LANDED."],
        ["HOIST BLOCKED - twistlocks not fully engaged", "Wait for the locks to finish moving (4/4). Also shown when "
                                                          "UNLOCK is pressed with no container locked."],
        ["UNLOCK BLOCKED - load is suspended, set it down first", "Also shown when trying to move the trolley with "
                                                                  "a seated, locked load. Lift first."],
        ["GANTRY BLOCKED", "STS only: set the load down and raise the spreader before gantry travel."],
        ["LOW SPREADER: Lift container holder up before moving crane", "Raise the empty spreader before trolley or gantry travel."],
    ], [0.5, 0.5]))

    s.append(H2("8.5  Scoring and pass criteria"))
    s.append(P("Every session gets four scores out of 100. The overall score is a weighted mix of them."))
    s.append(table([
        ["Score", "Weight", "How it is worked out"],
        ["Safety", "40%", "Starts at 100. Minus 3 per blocked command, or minus 12 for the serious ones (hoisting or "
                          "travelling while the locks move, pressing UNLOCK with nothing locked, dragging a "
                          "seated load). Minus 12 per E-stop, minus 15 per dropped-load impact, "
                          "minus 4 per rejected placement."],
        ["Accuracy", "25%", "Average distance of accepted placements from the slot centre: 5 cm or less = 100, "
                            "60 cm or more = 0."],
        ["Load control", "20%", "Largest load swing while carrying: 1.5 degrees or less = 100, 8 degrees or more "
                                "= 0. Minus 5 per high-swing warning and minus 2 per jerky trolley start or stop."],
        ["Efficiency", "15%", "Reference time divided by actual time (capped at 100), times the share of jobs completed."],
    ], [0.15, 0.1, 0.75]))
    s.append(P("The result is decided by these checks, in this order:", lead))
    s.append(table([
        ["Check", "Result"],
        ["Session left before the end", "ABANDONED (no valid result)"],
        ["A critical safety event happened", "NOT PASSED, whatever the score"],
        ["Not every job completed (for example after a dropped load)", "NOT PASSED"],
        ["Safety score below 80", "NOT PASSED"],
        ["Overall score 75 or higher", "PASSED (prototype rubric)"],
        ["Overall score 60 to 74", "NEEDS PRACTICE"],
        ["Overall score below 60", "NOT PASSED"],
    ], [0.6, 0.4]))
    s.append(note("The same rules score every experience, but only Operator Assessment has assistance turned off. "
                  "Use Assessment results when judging a trainee. Do not compare Explore or Guided Training scores "
                  "with Assessment scores."))
    return s


def section_10():
    s = [H1("9  Troubleshooting")]
    s.append(table([
        ["Problem", "Action"],
        ["Footer says \"No controller input detected\"", "Turn on both controllers, check batteries, hold them in "
                                                         "view of the headset. Re-pair them in the headset settings if needed."],
        ["Sticks do nothing", "Check the display. If DRIVES OFF, press CONTROL ON. If E-STOP, centre the controls "
                              "and press RESET. Read any blocked-command message (section 8.4)."],
        ["E-stop will not reset", "Make sure both sticks are in the middle and no seat joystick is held, then press RESET."],
        ["LOCK is refused", "Move the spreader exactly over the container and lower until LANDED."],
        ["Container will not lift", "Wait until all four lock lights are green."],
        ["Placement not accepted", "Check it is the correct target, centred and straight. Lock, lift and place it again."],
        ["Container fell and the session ended", "Unlock was pressed while it was hanging. Debrief, then RETRY SCENARIO."],
        ["View is too high, too low or outside the seat", "Use the headset's recenter function while the trainee "
                                                          "sits upright facing forward. The app re-seats the view."],
        ["Scenario 02 cannot be selected", "Explore only offers 01. Choose Guided Training or Operator Assessment."],
        ["How-to-play guide did not appear", "Press HOW TO PLAY in the lobby."],
        ["Strong load swing", "Release the stick early and let the load settle before set-down."],
        ["App freezes or the cabin does not load", "Close and reopen the app. If it repeats, tell the technical team."],
        ["Trainee feels unwell", "Stop at once, remove the headset, let them rest seated."],
    ], [0.36, 0.64]))
    return s


def section_11():
    s = [H1("10  Installing and updating (technical team)")]
    s.append(H2("10.1  Install"))
    s.append(steps([
        "Put the headset in developer mode, or use your organisation's VIVE device management tool.",
        "Install the app package on each headset (by USB or through device management).",
        "Open the app once, check the lobby appears and both controllers work in HOW TO PLAY.",
        "Record the headset, app version and date in the equipment log.",
    ]))
    s.append(H2("10.2  Update"))
    s.append(steps([
        "Install the new app package over the old one.",
        "Open the app, check the lobby appears and both controllers work in HOW TO PLAY.",
        "Run each scenario once in each allowed experience and complete at least one job.",
        "If the content, crane limits or scoring changed, update sections 8 and 11 of this SOP.",
    ]))
    return s


def section_12_13():
    s = [H1("11  Known limitations")]
    s.append(bullets([
        "Scoring uses a prototype rubric and crane values are placeholders. Results are not a certification.",
        "The PASS screen reads \"QUALIFIED / PASSED\". Explain to trainees that this is not a qualification.",
        "Quick Start is described in the lobby as \"one guided lift\", but scenario STS-01 has two containers.",
        "The Guided Training text says the twistlocks never release while a load hangs, but the app does allow it "
        "and treats it as a dropped load.",
        "Each E-stop press lowers the safety score, even when it was the right thing to do.",
        "The how-to-play guide opens by itself only on the first run on each headset.",
        "There is a left-handed stick layout in the app, but no menu option to switch it on.",
        "Crane control needs both controllers. Hand tracking alone cannot drive the crane.",
        "Seated use only. English only.",
        "Leaving with EXIT TO LOBBY or RETRY during a session ends it as ABANDONED.",
        "Some text inside the app refers to a different headset brand. The app targets HTC VIVE headsets.",
    ]))
    return s


# ------------------------------------------------------------------ build
def flat(items):
    out = []
    for x in items:
        out += x if isinstance(x, list) else [x]
    # bind headings and lead-in lines to the block that follows them, so none is left alone at a page foot
    merged, held = [], []
    for f in out:
        if isinstance(f, Paragraph) and getattr(f.style, "keepWithNext", 0):
            held.append(f)
            continue
        if held:
            inner = f._content if isinstance(f, KeepTogether) else [f]
            merged.append(KeepTogether(held + list(inner)))
            held = []
        else:
            merged.append(f)
    return merged + held


def build():
    doc = BaseDocTemplate(OUT, pagesize=A4, leftMargin=MARGIN, rightMargin=MARGIN, topMargin=20 * mm,
                          bottomMargin=20 * mm, title=f"{TITLE} - Standard Operating Procedure",
                          author=PRODUCT, subject=SUBTITLE)
    frame = Frame(MARGIN, 18 * mm, CONTENT_W, PAGE_H - 18 * mm - 17 * mm, id="body", showBoundary=0)
    cover_frame = Frame(MARGIN, 18 * mm, CONTENT_W, PAGE_H - 36 * mm, id="cover", showBoundary=0)
    doc.addPageTemplates([PageTemplate("cover", [cover_frame], onPage=draw_cover),
                          PageTemplate("body", [frame], onPage=draw_body)])
    story = cover_story() + [NextPageTemplate("body"), PageBreak()]
    for part in (section_1_to_4, section_5, section_6, section_7, section_8, section_10, section_11,
                 section_12_13):
        story += flat(part())
    doc.build(story)
    print(OUT)


if __name__ == "__main__":
    build()
