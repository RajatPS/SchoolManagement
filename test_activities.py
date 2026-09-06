import urllib.request
import html

BASE_URL = "http://localhost:5212"

pages_to_test = [
    ("/", "Home Page", [
        "Explore Our Activities",
        "Sports & Athletics",
        "Music & Choir",
        "Fine Arts & Studio",
        "Academic Competitions",
        "Bulletin Board",
        "Rangoli & Heritage",
        "Science Laboratories",
        "Biology Laboratory"
    ]),
    ("/Activities", "All Activities Hub", [
        "School Activities & Facilities",
        "All Facilities",
        "Sports & Physical",
        "Creative & Cultural",
        "Science & STEM",
        "Academic & Campus"
    ]),
    ("/Sports", "Sports & Athletics Page", [
        "Sports & Athletics",
        "Physical Education",
        "Outdoor Grounds",
        "Track & Field",
        "Cricket Academy"
    ]),
    ("/Music", "Music Page", [
        "Music & Performing Arts",
        "Performing Arts & Choir",
        "Acoustic Studios",
        "Vocal Training",
        "Instrumental Studio"
    ]),
    ("/Arts", "Fine Arts Page", [
        "Fine Arts & Visual Design",
        "Visual & Creative Arts",
        "Studio Space",
        "Clay Modeling",
        "Kala Sangam"
    ]),
    ("/Competitions", "Competitions Page", [
        "Academic Competitions & Olympiads",
        "Parliamentary Debating",
        "Model United Nations",
        "Debate & MUN Club"
    ]),
    ("/BulletinBoard", "Bulletin Board Page", [
        "School Bulletin Board & Notices",
        "Digital Updates",
        "Academic & Event Calendars",
        "The Franciscan Journal",
        "House League Standings"
    ]),
    ("/Rangoli", "Rangoli Page", [
        "Rangoli & Cultural Artistry",
        "Cultural Arts & Heritage",
        "Kolam",
        "Sanskar Bharti Shading",
        "Floral & Eco-Rangoli"
    ]),
    ("/ScienceLab", "Science Lab Page", [
        "Modern Science Laboratories",
        "STEM & Experimental Science",
        "Physics Mechanics & Optics",
        "Chemistry & Analytical Lab",
        "Lab Capacity"
    ]),
    ("/BiologyLab", "Biology Lab Page", [
        "Biology & Life Sciences Lab",
        "Life Sciences & Bio-Research",
        "Microscopy Center",
        "Microbiology & Slide Preparation",
        "Human Anatomy & Physiology"
    ]),
    ("/About", "About School Page", [
        "Our School",
        "Our philosophy",
        "Activities & Facilities"
    ]),
    ("/Admissions", "Admissions Page", [
        "Admissions",
        "St. Francis Academy"
    ]),
    ("/Exams", "Exams Page", [
        "Examinations",
        "St. Francis"
    ]),
    ("/Fees", "Fees Page", [
        "Fees",
        "St. Francis"
    ]),
    ("/Contact", "Contact Page", [
        "Contact",
        "St. Francis"
    ])
]

all_passed = True
print("=== TESTING SCHOOL ACTIVITIES & FACILITIES MODULE ===")
for path, name, expected_strings in pages_to_test:
    url = BASE_URL + path
    try:
        req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
        with urllib.request.urlopen(req, timeout=5) as response:
            status = response.status
            raw_body = response.read().decode('utf-8', errors='ignore')
            body = html.unescape(raw_body)
            
            if status != 200:
                print(f"[FAIL] {name} ({path}): HTTP status {status}")
                all_passed = False
                continue
                
            missing = [s for s in expected_strings if s.lower() not in body.lower()]
            if missing:
                print(f"[FAIL] {name} ({path}): Missing expected strings: {missing}")
                all_passed = False
            else:
                print(f"[PASS] {name} ({path}): HTTP 200, all {len(expected_strings)} check strings found.")
    except Exception as ex:
        print(f"[ERROR] {name} ({path}): {ex}")
        all_passed = False

if all_passed:
    print("\n>>> ALL 15 PAGES PASSED VERIFICATION WITH 100% SUCCESS! <<<")
else:
    print("\n>>> SOME TESTS FAILED <<<")
