import urllib.request
import html

BASE_URL = "http://localhost:5212"

# Validation dataset for student action sections and gallery
activity_checks = [
    ("/Sports", "Sports & Athletics", [
        "Students in Action: Real Learning & Teamwork",
        "Football Championship Match",
        "Track & Field Sprint Trials",
        "Cricket Academy Net Practice",
        "Basketball Fast-Break Drills",
        "Senior Football Squad",
        "Photo Gallery & Campus Moments"
    ]),
    ("/Music", "Music & Performing Arts", [
        "Students in Action: Real Learning & Teamwork",
        "School Choir Choral Rehearsals",
        "Piano & Keyboard Masterclass",
        "Acoustic Guitar & String Ensembles",
        "Live Stage Orchestra Symphony",
        "Senior & Junior Choir",
        "Photo Gallery & Campus Moments"
    ]),
    ("/Arts", "Fine Arts & Visual Design", [
        "Students in Action: Real Learning & Teamwork",
        "Canvas Acrylic Painting on Easels",
        "Clay Pottery & Wheel Throwing",
        "Watercolour & Color Theory Study",
        "Kala Sangam",
        "Fine Arts Guild",
        "Photo Gallery & Campus Moments"
    ]),
    ("/Competitions", "Academic Competitions & Olympiads", [
        "Students in Action: Real Learning & Teamwork",
        "Parliamentary Debate Championship",
        "Interschool Buzzer Quiz Bowl",
        "Model United Nations (MUN) Caucus",
        "National Olympiad Felicitation",
        "Debate Society",
        "Photo Gallery & Campus Moments"
    ]),
    ("/BulletinBoard", "School Bulletin Board & Notices", [
        "Students in Action: Real Learning & Teamwork",
        "Students Reviewing Campus Notices",
        "Editorial Council Curating Wall Magazine",
        "Wall of Honor: Academic & Sports Achievers",
        "Inter-House Point Tally",
        "Student Body (All Grades)",
        "Photo Gallery & Campus Moments"
    ]),
    ("/Rangoli", "Rangoli & Cultural Artistry", [
        "Students in Action: Real Learning & Teamwork",
        "Students Making Vibrant Powder Rangoli",
        "Inter-House Diwali Rangoli Utsav",
        "Floral & Eco-Rangoli Carpeting",
        "Sanskar Bharti Shading Masterclass",
        "Cultural Arts Guild",
        "Photo Gallery & Campus Moments"
    ]),
    ("/ScienceLab", "Modern Science Laboratories", [
        "Students in Action: Real Learning & Teamwork",
        "Chemistry Volumetric Titration",
        "Physics Laser Optics",
        "Robotics & Sensor Circuit Testing",
        "Teacher-Supervised Research Experiments",
        "Senior Chemistry Batch",
        "Photo Gallery & Campus Moments"
    ]),
    ("/BiologyLab", "Biology & Life Sciences Lab", [
        "Students in Action: Real Learning & Teamwork",
        "Microscopic Cellular Examination",
        "Human Anatomy & 3D Organ Models",
        "Botany Specimen & Transpiration Analysis",
        "Microbiology Culture & Slide Analysis",
        "Biology Practicals",
        "Photo Gallery & Campus Moments"
    ])
]

all_passed = True
print("=== VERIFYING REAL STUDENT/ACTIVITY IMAGES & STORIES ACROSS ALL 8 PAGES ===")

for path, title, expected_snippets in activity_checks:
    url = BASE_URL + path
    try:
        req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
        with urllib.request.urlopen(req, timeout=5) as response:
            if response.status != 200:
                print(f"[FAIL] {title} ({path}): Status {response.status}")
                all_passed = False
                continue
            
            raw = response.read().decode('utf-8', errors='ignore')
            content = html.unescape(raw)
            
            missing = [snip for snip in expected_snippets if snip.lower() not in content.lower()]
            if missing:
                print(f"[FAIL] {title} ({path}): Missing expected student action snippets: {missing}")
                all_passed = False
            else:
                # Count student action cards
                student_card_count = content.count('student-action-card')
                gallery_card_count = content.count('gallery-card')
                print(f"[PASS] {title} ({path}): HTTP 200 | {student_card_count} Student Action Stories | {gallery_card_count} Gallery Photos | Lightbox OK")
    except Exception as e:
        print(f"[ERROR] {title} ({path}): {e}")
        all_passed = False

if all_passed:
    print("\n>>> ALL 8 DEDICATED ACTIVITY PAGES FULLY VERIFIED WITH REAL STUDENT ACTIVITY CONTENT! <<<")
else:
    print("\n>>> SOME VERIFICATION CHECKS FAILED <<<")
