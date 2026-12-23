import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'ThirdSpace');

// Exercise the actual editor JavaScript with mocked browser controls.
const editor = fs.readFileSync(path.join(root, 'Views/Home/EditPostPage.cshtml'), 'utf8')
    .match(/<script>([\s\S]*?)<\/script>/)[1];
const element = () => ({
    value: '', hidden: false, textContent: '', dataset: {}, files: [],
    handlers: {}, addEventListener(event, fn) { this.handlers[event] = fn; },
    removeAttribute(name) { delete this[name]; }
});
const controls = Object.fromEntries([
    'ReplacementImage', 'imagePreview', 'imagePreviewPanel', 'removeImageButton',
    'undoImageButton', 'RemoveImage', 'imageError', 'imageButtonText'
].map(id => [id, element()]));
controls.imagePreview.dataset.original = '/uploads/posts/original.png';
controls.RemoveImage.value = 'false';
let revoked = false;
vm.runInNewContext(editor, {
    document: { getElementById: id => controls[id] },
    URL: { createObjectURL: () => 'blob:preview', revokeObjectURL: () => { revoked = true; } }
});
assert.equal(controls.imageButtonText.textContent, 'Change image');
controls.removeImageButton.handlers.click();
assert.equal(controls.RemoveImage.value, 'true');
assert.equal(controls.imagePreviewPanel.hidden, true);
controls.undoImageButton.handlers.click();
assert.equal(controls.RemoveImage.value, 'false');
assert.equal(controls.imagePreview.src, '/uploads/posts/original.png');
controls.ReplacementImage.files = [{ name: 'new.png', size: 100 }];
controls.ReplacementImage.handlers.change();
assert.equal(controls.imagePreview.src, 'blob:preview');
controls.ReplacementImage.files = [{ name: 'bad.txt', size: 100 }];
controls.ReplacementImage.handlers.change();
assert.match(controls.imageError.textContent, /valid JPG/);
assert.equal(revoked, true);
console.log('PASS: editor image state, removal, undo, valid replacement, invalid-file feedback.');

// Exercise the actual interaction handler's AJAX contract with mocked DOM.
const interaction = fs.readFileSync(path.join(root, 'wwwroot/js/post-interactions.js'), 'utf8');
const handlers = {};
const values = { '.like-count': { textContent: '0' }, '.like-label': { textContent: 'Likes' } };
const card = {
    dataset: { postId: '1', postType: 'home' },
    querySelector(key) { return key.includes('__RequestVerificationToken') ? { value: 'test-token' } : values[key]; }
};
const classes = new Set();
const button = {
    disabled: false,
    closest: () => card,
    classList: { toggle(key, enabled) { if (enabled) classes.add(key); else classes.delete(key); } },
    setAttribute(key, val) { this[key] = val; },
    querySelector: () => null
};
let expired = false, requestBody, alertMessage;
const document = {
    querySelectorAll: () => [],
    addEventListener(event, handler) { handlers[event] = handler; }
};
vm.runInNewContext(interaction, {
    document, URLSearchParams,
    fetch: async (url, options) => {
        requestBody = options.body.toString();
        assert.equal(url, '/Home/ToggleLike');
        return expired
            ? { status: 401, redirected: false, ok: false }
            : { status: 200, redirected: false, ok: true, json: async () => ({ success: true, liked: true, count: 1 }) };
    },
    alert: message => { alertMessage = message; }
});
const event = { target: { closest: selector => selector === '.like-button' ? button : null } };
await handlers.click(event);
assert.equal(values['.like-count'].textContent, 1);
assert.equal(values['.like-label'].textContent, 'Like');
assert.equal(button['aria-pressed'], 'true');
assert.ok(classes.has('liked'));
assert.ok(requestBody.includes('__RequestVerificationToken=test-token'));
assert.equal(button.disabled, false);
expired = true;
await handlers.click(event);
assert.match(alertMessage, /session has expired/);
assert.equal(values['.like-count'].textContent, 1);
assert.equal(button.disabled, false);
console.log('PASS: like count and label, state, anti-forgery token, expired-session handling, button reset.');
