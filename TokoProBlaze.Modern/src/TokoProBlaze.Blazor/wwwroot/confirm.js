// Dialog ya/tidak yang tidak memblokir browser, supaya sambungan Blazor tetap hidup selama user berpikir.
window.tokoConfirm = message => new Promise(resolve => {
    const dialog = document.createElement('dialog');
    dialog.style.cssText = 'margin:auto;max-width:28rem;border:1px solid #cbd5e1;border-radius:12px;padding:1.25rem;color:#0f172a';
    const text = document.createElement('p');
    text.textContent = message;
    const buttons = document.createElement('div');
    buttons.style.cssText = 'display:flex;gap:.75rem;justify-content:flex-end;margin-top:1rem';
    for (const [label, value, style] of [['Batal', '', 'border:1px solid #cbd5e1'], ['Lanjutkan', 'ya', 'background:#0369a1;color:#fff']]) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = label;
        button.style.cssText = 'border-radius:8px;padding:.4rem 1rem;' + style;
        button.onclick = () => dialog.close(value);
        buttons.append(button);
    }
    dialog.append(text, buttons);
    dialog.addEventListener('close', () => { dialog.remove(); resolve(dialog.returnValue === 'ya'); });
    document.body.append(dialog);
    dialog.showModal();
});
