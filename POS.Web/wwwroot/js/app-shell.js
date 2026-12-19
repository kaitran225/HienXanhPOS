document.addEventListener('DOMContentLoaded', () => {
  const toggle = document.querySelector('#sidebar-toggle');
  const shell = document.querySelector('#app-shell');
  if (toggle && shell) toggle.addEventListener('click', () => shell.classList.toggle('nav-open'));
});
