# St. Francis Academy — Build Prompt

Build a responsive ASP.NET Core MVC website for **St. Francis Academy**, a warm, trusted Indian school. The experience must feel educational, calm, welcoming, and polished—not commercial.

## Pages and content

- **Home:** memorable hero, school promise, learning pillars, principal message, visit CTA.
- **Our School:** philosophy, principal/leadership, history, and facilities (physics, chemistry, biology, computer labs, library, sports, arts, wellbeing).
- **Gallery:** filterable photos for art/science exhibitions, bulletin boards, celebrations, functions, assembly, field activities, and sports.
- **Teachers:** teacher cards; clicking a teacher opens an accessible modal with photo, qualifications, subject/role, experience, and contact route.
- **Admissions:** class-wise forms only while admission status is open. When closed, prominently show “Admissions are currently closed” with an enquiry CTA. Keep the status easy to change from one configuration value.
- **Fees:** parent payment-portal CTA, fee-related help, receipt information. Use a real secure payment provider only after approval.
- **Examinations:** time-sensitive exam-form status, notices, dates, and downloadable resources.
- **Contact:** address, phone, email, hours, enquiry form, and map placeholder.

## Reuse and code quality

- Use MVC layout, partial views, shared cards, shared page hero, and reusable components. Do not duplicate navigation, footers, buttons, status cards, or layout patterns.
- Keep custom styling in **one** `wwwroot/css/site.css` and interactivity in **one** `wwwroot/js/site.js`. Use CSS variables for all tokens.
- Reuse button classes (`btn`, `btn-primary`, `btn-outline`, `btn-light`) consistently. Do not create one-off button sizes/colors.
- Build mobile-first, semantic, keyboard-accessible pages with visible focus states, meaningful alt text, and responsive navigation.

## Visual system

- Background: warm white `#FCFBF8`; ink: navy `#12304A`; accent: warm brick `#B44A4A`; highlight: muted gold `#C7A25A`; soft surface: `#F3F0EA`.
- Typography: a refined serif for headings and a readable sans-serif for body text.
- Use generous whitespace, restrained shadows, rounded cards, consistent spacing, and no visual clutter. Never mix arbitrary colors or inconsistent controls.

## Missed topics to plan for

- Parent/student login dashboard, attendance, timetable, homework, report cards, and circulars.
- Role-based access for administrators, teachers, parents, and students.
- News/events calendar, achievements, alumni, transport, canteen, school policies, FAQs, careers, and emergency contacts.
- Admissions eligibility, document checklist, application tracking, seat availability, and consent/privacy notices.
- Real payment-provider integration, receipts, refunds, and data-security requirements.
- Content management workflow: staff should be able to update announcements, gallery photos, teachers, and admission/exam status without code changes.
- Legal pages: privacy policy, terms, child-safety policy, and accessibility statement.
