// Lightweight rich text editor for recipe steps; syncs markdown into the hidden Steps textarea.
const root = document.querySelector('[data-rich-editor]');
const editor = document.querySelector('#r-steps-editor');
const hidden = document.querySelector('#r-steps');
if (root && editor && hidden) {
  const escapeHtml = (value) => value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;');

  const inlineToHtml = (line) => {
    let text = escapeHtml(line);
    text = text.replace(/`([^`]+)`/g, '<code>$1</code>');
    text = text.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
    text = text.replace(/(?<!\*)\*([^*]+)\*(?!\*)/g, '<em>$1</em>');
    text = text.replace(/\[([^\]]+)\]\((https?:\/\/[^)\s]+)\)/g, '<a href="$2" target="_blank" rel="noopener">$1</a>');
    text = text.replace(/\[\[([^\[\]]+)\]\]/g, '<span class="rich-ing" contenteditable="false" data-ing="$1">$1</span>');
    return text;
  };

  const markdownToHtml = (markdown) => (markdown || '')
    .replace(/\r\n?/g, '\n')
    .split('\n')
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => `<div>${inlineToHtml(line.replace(/^#{1,6}\s+/, '').replace(/^(?:[-*+]|\d+[.)])\s+/, ''))}</div>`)
    .join('');

  const nodeToMarkdown = (node) => {
    if (node.nodeType === Node.TEXT_NODE) return (node.nodeValue || '').replace(/\u00a0/g, ' ');
    if (node.nodeType !== Node.ELEMENT_NODE) return '';
    const tag = node.tagName.toLowerCase();
    if (tag === 'br') return '\n';
    if (tag === 'span' && node.classList.contains('rich-ing')) return `[[${node.textContent.trim()}]]`;
    const inner = Array.from(node.childNodes).map(nodeToMarkdown).join('');
    if (tag === 'strong' || tag === 'b') return inner.trim() ? `**${inner.trim()}**` : '';
    if (tag === 'em' || tag === 'i') return inner.trim() ? `*${inner.trim()}*` : '';
    if (tag === 'code') return inner ? `\u0060${inner}\u0060` : '';
    if (tag === 'a') {
      const href = node.getAttribute('href') || '';
      return inner && /^https?:\/\//i.test(href) ? `[${inner.trim()}](${href})` : inner;
    }
    if (tag === 'div' || tag === 'p') return `${inner}\n`;
    return inner;
  };

  const htmlToMarkdown = () => Array.from(editor.childNodes)
    .map(nodeToMarkdown)
    .join('')
    .split('\n')
    .map((line) => line.trim())
    .filter(Boolean)
    .join('\n');

  const sync = () => { hidden.value = htmlToMarkdown(); };
  const html = markdownToHtml(hidden.value);
  editor.innerHTML = html || '<div><br></div>';
  sync();
  editor.addEventListener('input', sync);
  editor.addEventListener('blur', sync);
  editor.addEventListener('keydown', (event) => {
    if (event.key !== 'Enter' || event.shiftKey) return;
    event.preventDefault();
    const selection = window.getSelection();
    if (!selection || !selection.rangeCount) return;
    const range = selection.getRangeAt(0);
    range.deleteContents();
    let block = range.startContainer;
    while (block && block.parentNode !== editor) block = block.parentNode;
    const next = document.createElement('div');
    next.appendChild(document.createElement('br'));
    if (block && block.parentNode === editor) block.after(next);
    else editor.appendChild(next);
    const caret = document.createRange();
    caret.setStart(next, 0);
    caret.collapse(true);
    selection.removeAllRanges();
    selection.addRange(caret);
    sync();
  });

  const run = (cmd) => {
    editor.focus();
    if (cmd === 'bold') document.execCommand('bold');
    else if (cmd === 'italic') document.execCommand('italic');
    else if (cmd === 'clear') document.execCommand('removeFormat');
    else if (cmd === 'code') {
      const selection = window.getSelection();
      const text = selection?.toString() || '';
      if (text) document.execCommand('insertHTML', false, `<code>${escapeHtml(text)}</code>`);
      else document.execCommand('insertHTML', false, '<code>mã</code>');
    }
    sync();
  };

  root.querySelectorAll('[data-rich-cmd]').forEach((button) => {
    button.addEventListener('mousedown', (event) => event.preventDefault());
    button.addEventListener('click', () => run(button.dataset.richCmd));
  });

  let savedRange = null;
  const saveRange = () => {
    const selection = window.getSelection();
    if (selection && selection.rangeCount > 0 && editor.contains(selection.getRangeAt(0).startContainer)) {
      savedRange = selection.getRangeAt(0).cloneRange();
    }
  };
  editor.addEventListener('keyup', saveRange);
  editor.addEventListener('mouseup', saveRange);
  editor.addEventListener('blur', saveRange);

  const insertIngredient = (name) => {
    if (!name) return;
    editor.focus();
    const selection = window.getSelection();
    if (!selection) return;
    if (savedRange && editor.contains(savedRange.startContainer)) {
      selection.removeAllRanges();
      selection.addRange(savedRange);
    } else {
      const fallback = document.createRange();
      const last = editor.lastElementChild || editor;
      fallback.selectNodeContents(last);
      fallback.collapse(false);
      selection.removeAllRanges();
      selection.addRange(fallback);
    }
    const range = selection.getRangeAt(0);
    range.deleteContents();
    const chip = document.createElement('span');
    chip.className = 'rich-ing';
    chip.contentEditable = 'false';
    chip.dataset.ing = name;
    chip.textContent = name;
    range.insertNode(chip);
    range.setStartAfter(chip);
    range.collapse(true);
    selection.removeAllRanges();
    selection.addRange(range);
    saveRange();
    sync();
  };

  const ingredientSelect = root.querySelector('[data-step-ingredient]');
  ingredientSelect?.addEventListener('mousedown', saveRange);
  ingredientSelect?.addEventListener('focus', saveRange);
  ingredientSelect?.addEventListener('change', () => {
    insertIngredient(ingredientSelect.value);
    ingredientSelect.value = '';
  });
}
