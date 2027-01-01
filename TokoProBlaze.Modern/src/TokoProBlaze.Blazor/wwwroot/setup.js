(() => {
    const el = id => document.getElementById(id);
    const note = text => { el('pesan').textContent = text; el('pesan').classList.toggle('hidden', !text); };
    const server = () => ({ server: el('server').value, port: Number(el('port').value), user: el('user').value, password: el('password').value });

    async function send(method, path, body) {
        note('');
        try {
            const response = await fetch('setup/api/' + path, {
                method,
                headers: { 'X-Setup-Key': el('kunci').value, 'Content-Type': 'application/json' },
                body: body ? JSON.stringify(body) : undefined,
            });
            if (response.ok) return response.status === 204 ? {} : await response.json();
            if (response.status === 401) note('Kunci setup salah.');
            else if (response.status === 404) note('Setup tidak aktif: isi TOKOPRO_SETUP_KEY (minimal 12 karakter) di server.');
            else note((await response.json().catch(() => ({}))).message || 'Gagal.');
        } catch {
            note('Server belum bisa dihubungi.');
        }
        return null;
    }

    // Semua teks dari server dipasang lewat textContent, tidak pernah sebagai HTML.
    function make(tag, className, text) {
        const node = document.createElement(tag);
        node.className = className;
        if (text !== undefined) node.textContent = text;
        return node;
    }

    async function load() {
        const list = await send('GET', 'databases');
        if (!list) return false;
        el('terdaftar').replaceChildren(...list.map(item => {
            const row = make('li', 'flex items-center justify-between gap-2 py-2');
            const name = make('span', '', item.name);
            name.append(make('span', 'block text-xs text-slate-500', item.database + ' di ' + item.server));
            row.append(name);
            if (item.fixed) {
                row.append(make('span', 'text-xs text-slate-500', 'dari konfigurasi server'));
            } else {
                const remove = make('button', 'rounded-lg px-2 py-1 text-xs text-rose-700 ring-1 ring-rose-300', 'Cabut');
                remove.type = 'button';
                remove.onclick = async () => {
                    if (!confirm('Cabut ' + item.name + ' dari daftar? Databasenya tidak dihapus.')) return;
                    if (await send('DELETE', 'databases/' + encodeURIComponent(item.id))) await load();
                };
                row.append(remove);
            }
            return row;
        }));
        return true;
    }

    el('buka').onsubmit = async event => {
        event.preventDefault();
        if (await load()) {
            el('buka').classList.add('hidden');
            el('isi').classList.remove('hidden');
        }
    };

    el('cari').onsubmit = async event => {
        event.preventDefault();
        el('temuan').replaceChildren();
        const found = await send('POST', 'scan', server());
        if (!found) return;
        if (found.length === 0) note('Tidak ada database TokoPro yang bisa dibaca user ini.');
        el('temuan').replaceChildren(...found.map(item => {
            const row = make('li', 'flex items-center gap-2 py-2');
            const name = make('input', 'min-w-0 flex-1 rounded-lg border border-slate-300 px-2 py-1');
            name.value = item.company || item.database;
            name.setAttribute('aria-label', 'Nama untuk ' + item.database);
            const add = make('button', 'rounded-lg px-2 py-1 text-xs ring-1 ring-slate-300', 'Tambah');
            add.type = 'button';
            add.onclick = async () => {
                if (!await send('POST', 'databases', { server: server(), database: item.database, name: name.value })) return;
                await load();
                note(name.value + ' sudah bisa dipilih.');
            };
            const database = make('span', 'w-36 shrink-0 truncate', item.database);
            database.title = item.database;
            row.append(database, name, add);
            return row;
        }));
    };
})();
