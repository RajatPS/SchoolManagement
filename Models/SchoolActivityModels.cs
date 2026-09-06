namespace SchoolManagement.Models;

public class ActivityDetailViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string HeroImage { get; set; } = string.Empty;
    public string Overview { get; set; } = string.Empty;
    public string Philosophy { get; set; } = string.Empty;
    public List<StudentActivityAction> StudentActions { get; set; } = new();
    public List<ActivityFeature> Features { get; set; } = new();
    public List<ActivityGalleryItem> Gallery { get; set; } = new();
    public List<ActivityFact> QuickFacts { get; set; } = new();
    public List<string> Highlights { get; set; } = new();
    public string ScheduleInfo { get; set; } = string.Empty;
}

public class StudentActivityAction
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ActionBadge { get; set; } = string.Empty;
    public string StudentCohort { get; set; } = string.Empty;
}

public class ActivityFeature
{
    public string Icon { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class ActivityGalleryItem
{
    public string ImageUrl { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
}

public class ActivityFact
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public static class SchoolActivityData
{
    private static readonly Dictionary<string, ActivityDetailViewModel> Activities = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sports"] = new ActivityDetailViewModel
        {
            Slug = "Sports",
            Title = "Sports & Athletics",
            Subtitle = "Building endurance, discipline, and winning team spirit on and off the field.",
            Category = "Physical Education & Athletics",
            Icon = "bi-trophy-fill",
            HeroImage = "https://images.unsplash.com/photo-1574629810360-7efbbe195018?auto=format&fit=crop&w=1920&q=80",
            Overview = "At St. Francis Academy, sports and physical education form a cornerstone of student development. Our sprawling sports infrastructure encourages every student to discover their athletic potential, cultivate physical resilience, master tactical teamwork, and internalize the true spirit of sportsmanship.",
            Philosophy = "We believe that the values learned on the playing field—grit in adversity, humility in victory, and respect for opponents—are essential life skills that stay with students for a lifetime.",
            StudentActions = new()
            {
                new()
                {
                    Title = "Football Championship Match in Action",
                    Description = "Our Under-16 boys' and girls' football teams competing in the Inter-School District League on our regulation turf pitch under the guidance of NIS certified trainers.",
                    ImageUrl = "https://images.unsplash.com/photo-1574629810360-7efbbe195018?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Competitive Match",
                    StudentCohort = "Senior Football Squad (Grades 9–12)"
                },
                new()
                {
                    Title = "Track & Field Sprint Trials",
                    Description = "Students powering through 100m and 400m sprint heats on the synthetic 8-lane athletic track during morning conditioning and house selection trials.",
                    ImageUrl = "https://images.unsplash.com/photo-1526676037777-05a232554f77?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Track Trials",
                    StudentCohort = "Athletics Team (Grades 6–12)"
                },
                new()
                {
                    Title = "Cricket Academy Net Practice",
                    Description = "Young batsmen perfecting defensive footwork and seam-bowling techniques with automated bowling machines and batting coaches in our dedicated cricket nets.",
                    ImageUrl = "https://images.unsplash.com/photo-1531415074968-036ba1b575da?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Coaching Clinic",
                    StudentCohort = "Cricket Academy (Grades 5–10)"
                },
                new()
                {
                    Title = "Basketball Fast-Break Drills",
                    Description = "Junior and senior squads engaging in fast-break layups, defensive zone presses, and tactical team plays on our floodlit asphalt courts.",
                    ImageUrl = "https://images.unsplash.com/photo-1546519638-68e109498ffc?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Court Practice",
                    StudentCohort = "Basketball Squad (Grades 7–12)"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Outdoor Grounds", Value = "Full-size Football & Cricket field" },
                new() { Label = "Indoor Courts", Value = "Badminton & Table Tennis arena" },
                new() { Label = "Specialized Coaches", Value = "6 NIS Certified Trainers" },
                new() { Label = "Annual Event", Value = "Annual Athletic Meet & Inter-House Cups" }
            },
            Features = new()
            {
                new() { Icon = "bi-dribbble", Title = "Football & Basketball", Description = "Professional-grade football pitch with FIFA-standard turf markings and floodlit multi-tier basketball courts." },
                new() { Icon = "bi-bullseye", Title = "Cricket Academy", Description = "Dedicated net practice wickets, bowling machines, and certified coaches conducting round-the-year coaching sessions." },
                new() { Icon = "bi-stopwatch", Title = "Track & Field Athletics", Description = "400-meter synthetic running track, high jump pits, shot put zones, and hurdles training facilities." },
                new() { Icon = "bi-shield-check", Title = "Indoor Badminton & Gymnastics", Description = "Air-ventilated indoor sports arena featuring wooden flooring badminton courts and gymnastics apparatus." }
            },
            Highlights = new()
            {
                "State-level Under-16 Football Championship Finalists 2025-26",
                "District Interschool Cricket Tournament Winners (3 consecutive years)",
                "Daily morning conditioning and after-school sports academy options",
                "Full-time qualified sports physiotherapist and first-aid medical station on campus"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1574629810360-7efbbe195018?auto=format&fit=crop&w=800&q=80", Caption = "Inter-school football league matches", Tag = "Football" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1526676037777-05a232554f77?auto=format&fit=crop&w=800&q=80", Caption = "Track and field sprint trials", Tag = "Athletics" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1531415074968-036ba1b575da?auto=format&fit=crop&w=800&q=80", Caption = "Cricket net practice sessions", Tag = "Cricket" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1546519638-68e109498ffc?auto=format&fit=crop&w=800&q=80", Caption = "Basketball tournament drills", Tag = "Basketball" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1561643199-6425ebd698f4?auto=format&fit=crop&w=800&q=80", Caption = "Annual athletic meet relay finals", Tag = "Relay" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1517649763962-0c623266ddc0?auto=format&fit=crop&w=800&q=80", Caption = "Inter-house fitness competition", Tag = "Fitness" }
            },
            ScheduleInfo = "Regular P.E. periods 3 times a week for all grades. Specialized early morning coaching (6:30 AM - 7:45 AM) and after-school squads (3:30 PM - 5:00 PM)."
        },

        ["music"] = new ActivityDetailViewModel
        {
            Slug = "Music",
            Title = "Music & Performing Arts",
            Subtitle = "Fostering rhythm, soulful expression, and harmony across classical and contemporary genres.",
            Category = "Performing Arts & Choir",
            Icon = "bi-music-note-beamed",
            HeroImage = "https://images.unsplash.com/photo-1511671782779-c97d3d27a1d4?auto=format&fit=crop&w=1920&q=80",
            Overview = "Our vibrant Music Department offers students a rich auditory journey blending classical Indian heritage with Western instrumental techniques. From learning the foundational ragas and solfège to mastering acoustic instruments and choral harmony, every student finds their unique creative voice.",
            Philosophy = "Music is the universal language of emotion and intellect. Research consistently proves that musical education sharpens spatial-temporal cognition, mathematical intuition, and emotional resilience.",
            StudentActions = new()
            {
                new()
                {
                    Title = "School Choir Choral Rehearsals",
                    Description = "The 60-voice senior choir rehearsing multi-part vocal harmonies for the upcoming Annual Founders' Day gala in the main sound-insulated music studio.",
                    ImageUrl = "https://images.unsplash.com/photo-1465847899084-d164df4dedc6?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Choral Rehearsal",
                    StudentCohort = "Senior & Junior Choir (Grades 4–12)"
                },
                new()
                {
                    Title = "Piano & Keyboard Masterclass",
                    Description = "Students learning classical finger dexterity, scale progressions, and sight-reading sheet music on Yamaha 88-key weighted digital pianos.",
                    ImageUrl = "https://images.unsplash.com/photo-1520523839898-50712213388b?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Keyboards Clinic",
                    StudentCohort = "Instrumental Guild (Grades 3–10)"
                },
                new()
                {
                    Title = "Acoustic Guitar & String Ensembles",
                    Description = "Middle-school students practicing fingerpicking chords, strumming patterns, and acoustic duet arrangements in small tutor-led groups.",
                    ImageUrl = "https://images.unsplash.com/photo-1511671782779-c97d3d27a1d4?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Strings Studio",
                    StudentCohort = "Guitar Club (Grades 6–11)"
                },
                new()
                {
                    Title = "Live Stage Orchestra Symphony",
                    Description = "The St. Francis Symphony performing an orchestral blend of classical ragas and Western symphonic movements before an audience of 1,200.",
                    ImageUrl = "https://images.unsplash.com/photo-1514320291840-2e0a9bf2a9ae?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Concert Gala",
                    StudentCohort = "School Symphony Band (Grades 8–12)"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Instruments Taught", Value = "Keyboard, Guitar, Violin, Tabla, Flute, Drums" },
                new() { Label = "Acoustic Studios", Value = "2 Sound-insulated Studio Suites" },
                new() { Label = "School Choir", Value = "Senior & Junior Harmony Choirs (60+ Voices)" },
                new() { Label = "Certifications", Value = "Trinity College London & Gandharva Mahavidyalaya" }
            },
            Features = new()
            {
                new() { Icon = "bi-mic-fill", Title = "Vocal Training & Choir", Description = "Structured vocal exercises in Indian Classical (Khayal, Bhajan) and Western Choral arrangements with multi-part harmony." },
                new() { Icon = "bi-speaker-fill", Title = "Instrumental Studio", Description = "Equipped with professional digital pianos, acoustic guitars, violins, electronic drum kits, and traditional percussion." },
                new() { Icon = "bi-broadcast-pin", Title = "School Symphony & Band", Description = "The official St. Francis Brass & String Symphony performs at national day celebrations and state cultural galas." },
                new() { Icon = "bi-sliders", Title = "Digital Audio Production", Description = "Introductory MIDI synthesis and digital arrangement workstations for senior students interested in modern music composition." }
            },
            Highlights = new()
            {
                "Gold Medal in All-State Interschool Choir Symphony 2025",
                "100% distinction pass rate in Trinity College Grade Exams",
                "Annual 'Symphony Under the Stars' open-air musical fest",
                "Masterclasses conducted by visiting renowned classical maestros"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1514320291840-2e0a9bf2a9ae?auto=format&fit=crop&w=800&q=80", Caption = "Live stage performance at Annual Day", Tag = "Concert" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1511671782779-c97d3d27a1d4?auto=format&fit=crop&w=800&q=80", Caption = "Acoustic guitar and vocal rehearsal", Tag = "Studio" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1520523839898-50712213388b?auto=format&fit=crop&w=800&q=80", Caption = "Piano and keyboard technique classes", Tag = "Keyboards" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1465847899084-d164df4dedc6?auto=format&fit=crop&w=800&q=80", Caption = "School choir group practice session", Tag = "Choir" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1612225330812-01a9c6b355ec?auto=format&fit=crop&w=800&q=80", Caption = "Violin strings chamber ensemble", Tag = "Violin" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1519892300165-cb5542fb47c7?auto=format&fit=crop&w=800&q=80", Caption = "Rhythm percussion and tabla training", Tag = "Percussion" }
            },
            ScheduleInfo = "Integrated weekly music classes from Grade 1 to 10. Optional intensive instrumental club on Tuesdays and Thursdays."
        },

        ["arts"] = new ActivityDetailViewModel
        {
            Slug = "Arts",
            Title = "Fine Arts & Visual Design",
            Subtitle = "Where imagination meets technique — inspiring young artists to shape ideas through color, texture, and form.",
            Category = "Visual & Creative Arts",
            Icon = "bi-palette-fill",
            HeroImage = "https://images.unsplash.com/photo-1460661419200-fd4357a80a22?auto=format&fit=crop&w=1920&q=80",
            Overview = "The Fine Arts Studio at St. Francis Academy is a sunlit, inspiring sanctuary where creativity knows no bounds. Students explore various mediums including watercolours, acrylics, oil pastels, charcoal sketching, pottery, sculpture, calligraphy, and mixed-media installation art.",
            Philosophy = "We nurture artistic expression not merely as a recreational hobby, but as a disciplined mode of critical thinking, visual communication, and cultural appreciation.",
            StudentActions = new()
            {
                new()
                {
                    Title = "Canvas Acrylic Painting on Easels",
                    Description = "Young artists mixing custom palettes, experimenting with impasto brushwork, and rendering still-life landscapes under the guidance of senior art masters.",
                    ImageUrl = "https://images.unsplash.com/photo-1460661419200-fd4357a80a22?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Canvas Studio",
                    StudentCohort = "Fine Arts Guild (Grades 6–12)"
                },
                new()
                {
                    Title = "Clay Pottery & Wheel Throwing",
                    Description = "Students learning pottery wheel centering, hand-building pinch pots, terracotta vases, and glazing ceramics before firing in the campus kiln.",
                    ImageUrl = "https://images.unsplash.com/photo-1513364776144-60967b0f800f?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Pottery Workshop",
                    StudentCohort = "Ceramics Club (Grades 5–10)"
                },
                new()
                {
                    Title = "Watercolour & Color Theory Study",
                    Description = "Primary and middle school students learning wet-on-wet watercolor washes, color gradients, and perspective sketching techniques.",
                    ImageUrl = "https://images.unsplash.com/photo-1569172122301-bc500f309134?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Watercolors",
                    StudentCohort = "Junior Artists (Grades 3–8)"
                },
                new()
                {
                    Title = "Annual 'Kala Sangam' Public Exhibition",
                    Description = "Over 300 student-crafted paintings, sculptures, and architectural craft models curated and exhibited in the campus gallery for parents and art critics.",
                    ImageUrl = "https://images.unsplash.com/photo-1579783902614-a3fb3927b675?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Art Exhibition",
                    StudentCohort = "All Grades Exhibition"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Studio Space", Value = "2 Spacious Natural-light Art Studios" },
                new() { Label = "Mediums Offered", Value = "Acrylic, Watercolor, Charcoal, Clay Pottery, Printmaking" },
                new() { Label = "Exhibition Space", Value = "Annual 'Kala Sangam' Public Art Gallery" },
                new() { Label = "Pottery Wheel", Value = "Electric Pottery Wheels & Ceramic Kiln" }
            },
            Features = new()
            {
                new() { Icon = "bi-brush-fill", Title = "Painting & Drawing", Description = "Mastering perspective, light, shadow, colour theory, and anatomical sketching using diverse wet and dry media." },
                new() { Icon = "bi-box-seam", Title = "Clay Modeling & Pottery", Description = "Hands-on experience with terracotta clay, wheel throwing, hand-building techniques, and glaze application." },
                new() { Icon = "bi-layers-fill", Title = "Sculpture & Crafts", Description = "Origami, papier-mâché, woodblock printing, and 3D architectural craft modeling from sustainable recycled materials." },
                new() { Icon = "bi-vector-pen", Title = "Digital Illustration & Design", Description = "Graphic design basics, typography fundamentals, and digital drawing tablet workshops for senior grades." }
            },
            Highlights = new()
            {
                "National Children's Art Olympiad First Prize winner 2025",
                "Annual School Art Exhibition visited by over 1,500 parents and art critics",
                "Student artwork permanently displayed in campus galleries and community centres",
                "Workshops by prominent contemporary painters and sculptors"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1460661419200-fd4357a80a22?auto=format&fit=crop&w=800&q=80", Caption = "Canvas acrylic painting masterclass", Tag = "Painting" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1513364776144-60967b0f800f?auto=format&fit=crop&w=800&q=80", Caption = "Clay pottery and sculptural modeling", Tag = "Pottery" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1579783902614-a3fb3927b675?auto=format&fit=crop&w=800&q=80", Caption = "Student art exhibition showcase", Tag = "Exhibition" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1569172122301-bc500f309134?auto=format&fit=crop&w=800&q=80", Caption = "Watercolour color theory study", Tag = "Sketching" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1582201942988-13e60e4556ee?auto=format&fit=crop&w=800&q=80", Caption = "Collaborative campus mural project", Tag = "Mural" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1513519245088-0e12902e5a38?auto=format&fit=crop&w=800&q=80", Caption = "3D craft and sculpture design", Tag = "Sculpture" }
            },
            ScheduleInfo = "Studio sessions scheduled weekly for all classes. Advanced Art Guild meets every Wednesday afternoon."
        },

        ["competitions"] = new ActivityDetailViewModel
        {
            Slug = "Competitions",
            Title = "Academic Competitions & Olympiads",
            Subtitle = "Cultivating eloquence, strategic thinking, and intellectual bravery on inter-school and national stages.",
            Category = "Intellectual & Co-Curricular Competitions",
            Icon = "bi-award-fill",
            HeroImage = "https://images.unsplash.com/photo-1475721027785-f74eccf877e2?auto=format&fit=crop&w=1920&q=80",
            Overview = "St. Francis Academy fosters a vibrant competitive culture where students test their knowledge, sharpen quick-fire analytical faculties, and represent the institution at city, national, and international forums. We prepare students for debates, quizzes, Olympiads, and Model United Nations.",
            Philosophy = "Competitive engagement is about celebrating intellectual curiosity, learning graceful sportsmanship under pressure, and building confident public speaking abilities.",
            StudentActions = new()
            {
                new()
                {
                    Title = "Parliamentary Debate Championship",
                    Description = "Student debaters articulating well-researched arguments, points of information, and rebuttals at the podium in the State Invitational Debate Cup.",
                    ImageUrl = "https://images.unsplash.com/photo-1475721027785-f74eccf877e2?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Debate Podium",
                    StudentCohort = "Debate Society (Grades 8–12)"
                },
                new()
                {
                    Title = "Interschool Buzzer Quiz Bowl",
                    Description = "Quiz bowl teams collaborating within 5-second countdowns to solve rapid-fire questions across science, world history, astronomy, and current affairs.",
                    ImageUrl = "https://images.unsplash.com/photo-1523240795612-9a054b0db644?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Quiz Finals",
                    StudentCohort = "Quiz Masters Club (Grades 6–12)"
                },
                new()
                {
                    Title = "Model United Nations (MUN) Caucus",
                    Description = "Student delegates formally representing global member states, negotiating multilateral draft resolutions in simulated UN General Assembly sessions.",
                    ImageUrl = "https://images.unsplash.com/photo-1517486808906-6ca8b3f04846?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "MUN Assembly",
                    StudentCohort = "MUN Delegation (Grades 9–12)"
                },
                new()
                {
                    Title = "National Olympiad Felicitation",
                    Description = "Proud Franciscan scholars being awarded gold medals, merit certificates, and rolling shields for ranking in top percentiles in National Science & Math Olympiads.",
                    ImageUrl = "https://images.unsplash.com/photo-1567168544813-cc03465b4fa8?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Award Ceremony",
                    StudentCohort = "Olympiad Achievers"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Debate & MUN Club", Value = "Over 120 Active Delegates & Speakers" },
                new() { Label = "Olympiads Hosted", Value = "SOF (Maths, Science, Cyber, English), SilverZone" },
                new() { Label = "Trophies Won (2025)", Value = "48+ Inter-School Trophies & Medals" },
                new() { Label = "Annual Flagship Event", Value = "The Francis Inter-School Invitational Conclave" }
            },
            Features = new()
            {
                new() { Icon = "bi-chat-quote-fill", Title = "Parliamentary Debating", Description = "Training in Asian and British Parliamentary formats, spontaneous argumentation, rebuttal formulation, and oratorical poise." },
                new() { Icon = "bi-question-diamond-fill", Title = "General Knowledge & Quizzing", Description = "Weekly buzzer quizzes spanning history, science, pop culture, current affairs, geo-politics, and technology." },
                new() { Icon = "bi-globe-americas", Title = "Model United Nations (MUN)", Description = "Simulated UN assemblies where students represent countries, draft working papers, and negotiate multilateral resolutions." },
                new() { Icon = "bi-calculator-fill", Title = "STEM & Olympiad Prep", Description = "Targeted mentoring for National Science Olympiad, International Mathematics Olympiad, and NTSE examinations." }
            },
            Highlights = new()
            {
                "Best Delegation Award at the State Model United Nations Conference 2025",
                "First Place at National Heritage India Interschool Quiz",
                "International Math Olympiad top-50 national ranking recipients",
                "Active mentorship by alumni studying at top tier universities worldwide"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1475721027785-f74eccf877e2?auto=format&fit=crop&w=800&q=80", Caption = "Inter-school public speaking championship", Tag = "Debate" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1523240795612-9a054b0db644?auto=format&fit=crop&w=800&q=80", Caption = "Collaborative quiz bowl preparation", Tag = "Quiz" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1517486808906-6ca8b3f04846?auto=format&fit=crop&w=800&q=80", Caption = "Model UN caucus session and debate", Tag = "MUN" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1567168544813-cc03465b4fa8?auto=format&fit=crop&w=800&q=80", Caption = "Olympiad medal ceremony felicitation", Tag = "Awards" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1544531585-9847b68c8c86?auto=format&fit=crop&w=800&q=80", Caption = "Auditorium speech & elocution address", Tag = "Speech" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1531482615713-2afd69097998?auto=format&fit=crop&w=800&q=80", Caption = "STEM Hackathon innovation presentation", Tag = "Innovation" }
            },
            ScheduleInfo = "Debate and Quiz clubs meet every Monday and Friday during co-curricular hour. Olympiad prep clinics run on Saturday mornings."
        },

        ["bulletinboard"] = new ActivityDetailViewModel
        {
            Slug = "BulletinBoard",
            Title = "School Bulletin Board & Notices",
            Subtitle = "Stay updated with announcements, event circulars, student achievements, and the school calendar.",
            Category = "Campus Life & Announcements",
            Icon = "bi-pin-angle-fill",
            HeroImage = "https://images.unsplash.com/photo-1588072432836-e10032774350?auto=format&fit=crop&w=1920&q=80",
            Overview = "The School Bulletin Board serves as the central informational hearth for our vibrant campus community. Here, students, parents, and visitors find authentic updates on upcoming cultural festivals, examination schedules, club activities, house standings, and accolades won by our students.",
            Philosophy = "Transparent, timely, and organized communication binds the school family together and fosters a deep sense of shared celebration and purpose.",
            StudentActions = new()
            {
                new()
                {
                    Title = "Students Reviewing Campus Notices & Schedules",
                    Description = "Students gathering around the primary quadrangle notice boards between class bells to check examination timetables, club trial rosters, and sports schedules.",
                    ImageUrl = "https://images.unsplash.com/photo-1588072432836-e10032774350?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Daily Notices",
                    StudentCohort = "Student Body (All Grades)"
                },
                new()
                {
                    Title = "Editorial Council Curating Wall Magazine",
                    Description = "Student editors designing and pinning up creative writing pieces, editorial articles, poems, and photo-essays for the monthly 'Franciscan' wall edition.",
                    ImageUrl = "https://images.unsplash.com/photo-1524178232363-1fb2b075b655?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Student Editorial",
                    StudentCohort = "Editorial Council (Grades 9–12)"
                },
                new()
                {
                    Title = "Wall of Honor: Academic & Sports Achievers",
                    Description = "Celebrating outstanding student rank holders, Olympiad distinction recipients, and sports MVPs on the central lobby Wall of Honor.",
                    ImageUrl = "https://images.unsplash.com/photo-1509062522246-3755977927d7?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Wall of Fame",
                    StudentCohort = "Term Achievers"
                },
                new()
                {
                    Title = "Inter-House Point Tally & League Standings",
                    Description = "Live house standings board showing weekly updated points earned by Red, Blue, Green, and Gold houses in co-curriculars and academic events.",
                    ImageUrl = "https://images.unsplash.com/photo-1522202176988-66273c2fd55f?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "House Trophy",
                    StudentCohort = "House Captains & Teams"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Digital Updates", Value = "Updated daily by Student Editorial Council" },
                new() { Label = "House Points", Value = "Live leaderboards for Red, Blue, Green, & Gold Houses" },
                new() { Label = "Student Column", Value = "Monthly student-authored school magazine 'The Franciscan'" },
                new() { Label = "Circulars", Value = "Downloadable official school circulars & timetables" }
            },
            Features = new()
            {
                new() { Icon = "bi-calendar-event-fill", Title = "Academic & Event Calendars", Description = "Comprehensive term schedules, parent-teacher meeting timetables, holiday lists, and annual celebration dates." },
                new() { Icon = "bi-star-fill", Title = "Wall of Honor", Description = "Spotlighting student of the month, academic rank holders, sports champions, and community service leaders." },
                new() { Icon = "bi-newspaper", Title = "The Franciscan Journal", Description = "Creative writing pieces, editorial essays, poetry, and book reviews contributed by our young writers." },
                new() { Icon = "bi-megaphone-fill", Title = "House League Standings", Description = "Weekly updated scores for the Inter-House Cock-House Trophy across academics, sports, and cultural events." }
            },
            Highlights = new()
            {
                "Official publication of the 2026-27 Academic Year Annual Calendar",
                "Congratulations to Gold House for leading the 2025 Winter House Cup",
                "Upcoming Annual Science & Art Carnival scheduled for this month",
                "Parent-Teacher Consultation Schedule posted for all grades"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1588072432836-e10032774350?auto=format&fit=crop&w=800&q=80", Caption = "Campus bulletin board updates and announcements", Tag = "Notices" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1524178232363-1fb2b075b655?auto=format&fit=crop&w=800&q=80", Caption = "Student editorial council designing wall displays", Tag = "Editorial" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1434030216411-0b793f4b4173?auto=format&fit=crop&w=800&q=80", Caption = "Academic calendar and examination schedules", Tag = "Calendar" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1509062522246-3755977927d7?auto=format&fit=crop&w=800&q=80", Caption = "Student achievements and awards felicitation", Tag = "Honors" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1522202176988-66273c2fd55f?auto=format&fit=crop&w=800&q=80", Caption = "House captain team scoring consultations", Tag = "Houses" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1455390582262-044cdead277a?auto=format&fit=crop&w=800&q=80", Caption = "Creative writing wall and essay spotlights", Tag = "Writing" }
            },
            ScheduleInfo = "Notices updated daily at 8:00 AM and 2:00 PM. Digital circulars are synchronized directly with the portal notice board."
        },

        ["rangoli"] = new ActivityDetailViewModel
        {
            Slug = "Rangoli",
            Title = "Rangoli & Cultural Artistry",
            Subtitle = "Honoring Indian heritage through kaleidoscopic geometric patterns, floral arrangements, and festival artistry.",
            Category = "Cultural Arts & Heritage",
            Icon = "bi-flower1",
            HeroImage = "https://images.unsplash.com/photo-1605371924599-2d0365da1ae0?auto=format&fit=crop&w=1920&q=80",
            Overview = "Rangoli is an integral component of our cultural arts curriculum, celebrating India's rich aesthetic legacy. Through vibrant powders, flower petals, pulses, and sand, students learn the sacred geometry, mathematical symmetry, and cultural storytelling embedded in traditional and contemporary Rangoli.",
            Philosophy = "Creating Rangoli instills patience, spatial precision, colour equilibrium, and a proud appreciation for our shared civilizational traditions.",
            StudentActions = new()
            {
                new()
                {
                    Title = "Students Making Vibrant Powder Rangoli",
                    Description = "Student teams applying dry herbal dyes and colored powder with thumb and index finger precision to create symmetry mandalas across the auditorium foyer.",
                    ImageUrl = "https://images.unsplash.com/photo-1605371924599-2d0365da1ae0?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Rangoli Creation",
                    StudentCohort = "Cultural Arts Guild (Grades 4–12)"
                },
                new()
                {
                    Title = "Inter-House Diwali Rangoli Utsav",
                    Description = "House squads collaborating within a 3-hour timed window to execute thematic 12x12 foot cultural Rangoli masterpieces centered on peace and biodiversity.",
                    ImageUrl = "https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Inter-House Utsav",
                    StudentCohort = "House Art Representatives"
                },
                new()
                {
                    Title = "Floral & Eco-Rangoli Carpeting",
                    Description = "Students arranging thousands of fresh orange marigolds, yellow chrysanthemums, and rose petals for the grand campus Founders' Day welcome arch.",
                    ImageUrl = "https://images.unsplash.com/photo-1563245372-f21724e3856d?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Floral Carpet",
                    StudentCohort = "Eco & Heritage Club"
                },
                new()
                {
                    Title = "Sanskar Bharti Shading Masterclass",
                    Description = "Senior students mastering complex concentric circular borders, multi-hue gradient shading, and fine white relief outlining.",
                    ImageUrl = "https://images.unsplash.com/photo-1603565816030-6b389eeb23cb?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Shading Art",
                    StudentCohort = "Senior Rangoli Artists"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Styles Practiced", Value = "Kolam, Alpana, Sanskar Bharti, Floral, Freehand" },
                new() { Label = "Competitions", Value = "Inter-House Diwali & Republic Day Rangoli Utsav" },
                new() { Label = "Materials Used", Value = "Natural herbal dyes, dry rice powder, marigold petals" },
                new() { Label = "Campus Displays", Value = "Festival decor designed entirely by student teams" }
            },
            Features = new()
            {
                new() { Icon = "bi-grid-3x3-gap-fill", Title = "Geometric & Kolam Patterns", Description = "Mastering grid-based dot patterns (Pulli Kolam) and mathematical symmetrical mandalas." },
                new() { Icon = "bi-flower2", Title = "Floral & Eco-Rangoli", Description = "Creating stunning sustainable carpets using fresh marigold, rose petals, leaves, grains, and organic colors." },
                new() { Icon = "bi-stars", Title = "Sanskar Bharti Shading", Description = "Advanced freehand line art, finger drawing techniques, and smooth shaded color gradient blends." },
                new() { Icon = "bi-trophy", Title = "Inter-House Rangoli Festivals", Description = "Themed competitions where house teams execute grand 10x10 foot thematic artworks celebrating national unity." }
            },
            Highlights = new()
            {
                "Grand 50-foot campus entrance floral Rangoli on Annual Founders' Day",
                "Winner of the City Heritage Conservation Society Art Trophy",
                "Workshops on traditional Kolam mathematics and symmetry algorithms",
                "All materials sourced 100% biodegradable and eco-friendly"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1605371924599-2d0365da1ae0?auto=format&fit=crop&w=800&q=80", Caption = "Traditional festive floral and powder Rangoli", Tag = "Festivals" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1603565816030-6b389eeb23cb?auto=format&fit=crop&w=800&q=80", Caption = "Intricate symmetry and color blending", Tag = "Symmetry" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1544717305-2782549b5136?auto=format&fit=crop&w=800&q=80", Caption = "Inter-house cultural competition collaboration", Tag = "Teamwork" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1513151233558-d860c5398176?auto=format&fit=crop&w=800&q=80", Caption = "Festival celebration campus decor", Tag = "Heritage" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1563245372-f21724e3856d?auto=format&fit=crop&w=800&q=80", Caption = "Fresh marigold and rose petal arrangement", Tag = "Eco-Floral" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1583847268964-b28dc8f51f92?auto=format&fit=crop&w=800&q=80", Caption = "Traditional festive lighting and rangoli showcase", Tag = "Diwali" }
            },
            ScheduleInfo = "Rangoli & Cultural Club meets on Friday afternoons. Special festival workshops organized before Diwali, Pongal, and National Days."
        },

        ["sciencelab"] = new ActivityDetailViewModel
        {
            Slug = "ScienceLab",
            Title = "Modern Science Laboratories",
            Subtitle = "Where curiosity transforms into scientific inquiry through hands-on physics, chemistry, and experimental rigor.",
            Category = "STEM & Experimental Science",
            Icon = "bi-radioactive",
            HeroImage = "https://images.unsplash.com/photo-1532094349884-543bc11b234d?auto=format&fit=crop&w=1920&q=80",
            Overview = "Our Physics and Chemistry laboratories are built to international safety standards and equipped with advanced instrumentation. Students do not simply read about scientific principles in textbooks—they test hypotheses, measure kinematic forces, conduct titration reactions, and discover the laws that govern our universe.",
            Philosophy = "Experiential experimentation is the catalyst of true scientific temper. We teach students to observe meticulously, record objectively, and deduce logically.",
            StudentActions = new()
            {
                new()
                {
                    Title = "Chemistry Volumetric Titration & Solutions",
                    Description = "Students wearing safety lab coats and goggles measuring precise acid-base neutralizations using calibrated burettes, pipettes, and indicator reagents.",
                    ImageUrl = "https://images.unsplash.com/photo-1532094349884-543bc11b234d?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Chemistry Lab",
                    StudentCohort = "Senior Chemistry Batch (Grades 9–12)"
                },
                new()
                {
                    Title = "Physics Laser Optics & Wave Mechanics",
                    Description = "Students aligning optical laser benches, prism spectrometers, and diffraction gratings to calculate focal lengths and wave interference patterns.",
                    ImageUrl = "https://images.unsplash.com/photo-1507668077129-56e32842fceb?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Physics Lab",
                    StudentCohort = "Physics Practicals (Grades 10–12)"
                },
                new()
                {
                    Title = "Robotics & Sensor Circuit Testing",
                    Description = "Middle-school students assembling Arduino microcontrollers, soldering sensor modules, and coding automated obstacle-avoidance robots.",
                    ImageUrl = "https://images.unsplash.com/photo-1581091226825-a6a2a5aee158?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Robotics Lab",
                    StudentCohort = "Robotics Club (Grades 6–10)"
                },
                new()
                {
                    Title = "Teacher-Supervised Research Experiments",
                    Description = "Lab demonstrators and faculty mentoring students during open-lab hours as they formulate hypotheses for regional CBSE Science Exhibitions.",
                    ImageUrl = "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Mentored Research",
                    StudentCohort = "Young Scientists Circle"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Lab Capacity", Value = "40 individual workstations per lab" },
                new() { Label = "Safety Features", Value = "Chemical fume hoods, eye-wash stations, fire dampeners" },
                new() { Label = "Equipment", Value = "Spectrophotometers, optical benches, digital multimeters" },
                new() { Label = "Lab Technicians", Value = "Full-time certified lab demonstrators on duty" }
            },
            Features = new()
            {
                new() { Icon = "bi-speedometer2", Title = "Physics Mechanics & Optics Lab", Description = "Equipped with precision laser benches, vernier calipers, screw gauges, resonance tubes, and prism spectrometers." },
                new() { Icon = "bi-droplet-half", Title = "Chemistry & Analytical Lab", Description = "Individual gas-burner points, burettes, analytical balances, pH meters, and calibrated reagent dispensers." },
                new() { Icon = "bi-cpu", Title = "Electronics & Robotics Station", Description = "Arduino kits, circuit breadboards, cathode ray oscilloscopes, and sensor modules for budding engineers." },
                new() { Icon = "bi-shield-check", Title = "Safety-First Environment", Description = "Personal protective equipment (PPE), non-slip acid-resistant tiling, and strict experimental safety protocols." }
            },
            Highlights = new()
            {
                "First Prize at Regional CBSE Science Exhibition for Renewable Energy Project",
                "Students published research in National Young Scientists' Digest",
                "Over 120 guided lab experiments in the annual physics and chemistry curriculum",
                "Regular guest lectures by research scientists from premier institutes"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1532094349884-543bc11b234d?auto=format&fit=crop&w=800&q=80", Caption = "Chemistry analytical titrations and reagent study", Tag = "Chemistry" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1507668077129-56e32842fceb?auto=format&fit=crop&w=800&q=80", Caption = "Physics optical bench and wave experiments", Tag = "Physics" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1581091226825-a6a2a5aee158?auto=format&fit=crop&w=800&q=80", Caption = "Robotics and circuit testing station", Tag = "Robotics" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=800&q=80", Caption = "Collaborative student experiment research", Tag = "Research" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1576086213369-97a306d36557?auto=format&fit=crop&w=800&q=80", Caption = "Chemical reaction colorimetry testing", Tag = "Solutions" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1518152006812-edab29b069ac?auto=format&fit=crop&w=800&q=80", Caption = "Laboratory safety protocol practicals", Tag = "Safety" }
            },
            ScheduleInfo = "Practical lab classes conducted twice a week for middle school and three times weekly for senior secondary science students."
        },

        ["biologylab"] = new ActivityDetailViewModel
        {
            Slug = "BiologyLab",
            Title = "Biology & Life Sciences Lab",
            Subtitle = "Exploring the wonders of life, cellular microbiology, botany, genetics, and anatomical sciences.",
            Category = "Life Sciences & Bio-Research",
            Icon = "bi-heart-pulse-fill",
            HeroImage = "https://images.unsplash.com/photo-1579154204601-01588f351e67?auto=format&fit=crop&w=1920&q=80",
            Overview = "The Biology & Life Sciences Laboratory at St. Francis Academy is a state-of-the-art facility dedicated to unraveling the marvels of living organisms. From microscopic cellular structures and genetic models to plant physiology and human anatomy, the lab provides an immersive foundation for future medical and bio-engineering scholars.",
            Philosophy = "Understanding biology inspires deep reverence for all living systems and empowers students to tackle 21st-century environmental, health, and biomedical challenges.",
            StudentActions = new()
            {
                new()
                {
                    Title = "Microscopic Cellular Examination",
                    Description = "Students preparing onion root tip slides, staining with safranin, and viewing cell mitosis under high-magnification binocular compound microscopes.",
                    ImageUrl = "https://images.unsplash.com/photo-1579154204601-01588f351e67?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Microscopy Center",
                    StudentCohort = "Biology Practicals (Grades 8–12)"
                },
                new()
                {
                    Title = "Human Anatomy & 3D Organ Models",
                    Description = "Senior biology scholars assembling and studying 3D detachable human organ mannequins, ventricular heart models, and cranial nervous pathways.",
                    ImageUrl = "https://images.unsplash.com/photo-1581093458791-9f3c3900df4b?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Anatomy Lab",
                    StudentCohort = "Pre-Medical Aspirants (Grades 11–12)"
                },
                new()
                {
                    Title = "Botany Specimen & Transpiration Analysis",
                    Description = "Students using Ganong's photometers to measure transpiration rates across various plant species collected from the campus botanical garden.",
                    ImageUrl = "https://images.unsplash.com/photo-1530497610245-94d3c16cda28?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Botany Station",
                    StudentCohort = "Botany Club (Grades 7–10)"
                },
                new()
                {
                    Title = "Microbiology Culture & Slide Analysis",
                    Description = "Students observing bacterial gram-staining cultures and pond water protozoa under dark-field illumination with lab demonstrator guidance.",
                    ImageUrl = "https://images.unsplash.com/photo-1582719508461-905c673771fd?auto=format&fit=crop&w=800&q=80",
                    ActionBadge = "Microbiology",
                    StudentCohort = "Life Sciences Research Group"
                }
            },
            QuickFacts = new()
            {
                new() { Label = "Microscopy Center", Value = "25 High-magnification Binocular & Compound Microscopes" },
                new() { Label = "Specimen Museum", Value = "200+ Preserved botanical and zoological specimens" },
                new() { Label = "Anatomy Models", Value = "3D Detachable human organ and skeletal replicas" },
                new() { Label = "Botanical Garden", Value = "Connected campus herbarium & medicinal plant garden" }
            },
            Features = new()
            {
                new() { Icon = "bi-search", Title = "Microbiology & Slide Preparation", Description = "Techniques for specimen staining, permanent slide preparation, cell division mitosis observation, and bacterial culture study." },
                new() { Icon = "bi-diagram-3-fill", Title = "Human Anatomy & Physiology", Description = "Full-size articulated skeletal models, working circulatory replicas, torso mannequins, and neural pathway demonstrations." },
                new() { Icon = "bi-flower3", Title = "Botany & Plant Physiology", Description = "Study of photosynthesis rates using photometers, transpiration apparatus, cross-section slide analysis, and hydroponics." },
                new() { Icon = "bi-tree-fill", Title = "Ecology & Environmental Biology", Description = "Soil testing kits, water quality analysis apparatus, and field study equipment for campus biodiversity tracking." }
            },
            Highlights = new()
            {
                "Campus biodiversity mapping project cataloged 85+ indigenous plant and bird species",
                "Special mentorship program for students aspiring for NEET and medical careers",
                "Annual Biotechnology & Genetic Engineering awareness seminar",
                "Zero-harm policy: all anatomical studies conducted using ethical 3D physical and digital models"
            },
            Gallery = new()
            {
                new() { ImageUrl = "https://images.unsplash.com/photo-1579154204601-01588f351e67?auto=format&fit=crop&w=800&q=80", Caption = "High-precision compound microscope observation", Tag = "Microscopy" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1530497610245-94d3c16cda28?auto=format&fit=crop&w=800&q=80", Caption = "Botany slide examination and specimen study", Tag = "Botany" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1581093458791-9f3c3900df4b?auto=format&fit=crop&w=800&q=80", Caption = "Cellular biology slide analysis", Tag = "Cell Biology" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1518152006812-edab29b069ac?auto=format&fit=crop&w=800&q=80", Caption = "Anatomy and human physiological models", Tag = "Anatomy" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1582719508461-905c673771fd?auto=format&fit=crop&w=800&q=80", Caption = "Microbiology culture petri dish analysis", Tag = "Microbiology" },
                new() { ImageUrl = "https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=800&q=80", Caption = "Campus botanical herbarium classification", Tag = "Herbarium" }
            },
            ScheduleInfo = "Practical sessions held weekly with dedicated open-lab research hours on Saturday afternoons for senior biology students."
        }
    };

    public static IEnumerable<ActivityDetailViewModel> GetAllActivities() => Activities.Values;

    public static ActivityDetailViewModel? GetActivity(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;
        Activities.TryGetValue(slug.Trim(), out var act);
        return act;
    }
}
