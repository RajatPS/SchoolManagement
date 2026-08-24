document.addEventListener('DOMContentLoaded', () => {
  const toggle = document.querySelector('[data-menu-toggle]');
  const menu = document.querySelector('[data-nav-menu]');
  toggle?.addEventListener('click', () => { const open = menu.classList.toggle('open'); toggle.setAttribute('aria-expanded', open); });
  document.querySelectorAll('[data-filter]').forEach(button => button.addEventListener('click', () => { document.querySelectorAll('[data-filter]').forEach(item => item.classList.remove('active')); button.classList.add('active'); const category = button.dataset.filter; document.querySelectorAll('.gallery-grid figure').forEach(item => item.hidden = category !== 'all' && item.dataset.category !== category); }));
  const teachers = { anjali: { name: 'Mrs. Anjali Verma', role: 'Principal', education: 'M.A., B.Ed. | 22 years in education', image: 'https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?auto=format&fit=crop&w=600&q=80', text: 'Mrs. Verma leads our school with a belief that every child deserves to be seen, heard, and challenged.' }, rahul: { name: 'Mr. Rahul Mehta', role: 'Head of Science', education: 'M.Sc. Physics, B.Ed. | 14 years experience', image: 'https://images.unsplash.com/photo-1560250097-0b93528c311a?auto=format&fit=crop&w=600&q=80', text: 'Mr. Mehta makes science tangible through experiments, questions, and real-world discovery.' }, nisha: { name: 'Ms. Nisha Kapoor', role: 'English Department', education: 'M.A. English, B.Ed. | 11 years experience', image: 'https://images.unsplash.com/photo-1580489944761-15a19d654956?auto=format&fit=crop&w=600&q=80', text: 'Ms. Kapoor helps students find confidence and clarity in every story they tell.' } };
  const modal = document.querySelector('[data-teacher-modal]'); const modalContent = document.querySelector('[data-modal-content]');
  document.querySelectorAll('.teacher-trigger').forEach(button => button.addEventListener('click', () => { const teacher = teachers[button.dataset.teacher]; modalContent.innerHTML = `<div class="modal-profile"><img src="${teacher.image}" alt="${teacher.name}"><div><p class="eyebrow">${teacher.role}</p><h2>${teacher.name}</h2><p><strong>Qualifications</strong><br>${teacher.education}</p><p>${teacher.text}</p><a class="text-link" href="/Home/Contact">Contact the school →</a></div></div>`; modal.showModal(); }));
  document.querySelector('[data-modal-close]')?.addEventListener('click', () => modal.close()); modal?.addEventListener('click', event => { if (event.target === modal) modal.close(); });
  document.querySelector('[data-demo-form]')?.addEventListener('submit', event => { event.preventDefault(); event.currentTarget.querySelector('.form-message').textContent = 'Thank you. Your message has been received.'; event.currentTarget.reset(); });
});

window.adminSearch = function ({ input, targets, endpoint, results, keys }) {
  const field = document.getElementById(input);
  const inputs = [field, ...targets.map(id => document.getElementById(id))].filter(Boolean);
  if (!field || !endpoint) return;
  let timer;
  const load = () => {
    const params = new URLSearchParams();
    keys.forEach((key, index) => params.set(key, (inputs[index]?.value || '').trim()));
    fetch(`${endpoint}?${params}`).then(response => response.text()).then(html => { document.getElementById(results).innerHTML = html; });
  };
  inputs.forEach(element => element.addEventListener(element === field ? 'input' : 'change', () => { clearTimeout(timer); timer = setTimeout(load, 220); }));
};
