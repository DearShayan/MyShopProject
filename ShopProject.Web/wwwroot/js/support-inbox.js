(() => {
  const root = document.querySelector('[data-support-inbox]');
  if (!root) return;
  const list = root.querySelector('[data-ticket-list]');
  const customerMode = root.dataset.mode === 'customer';
  const form = root.querySelector('.support-inbox-filters');
  const connectionLabel = root.querySelector('[data-inbox-connection]');
  const activeId = Number(root.dataset.activeTicket) || 0;
  let connection, timer, refreshPending = false;
  const setConnection = text => { if (connectionLabel) connectionLabel.lastChild.textContent = ` ${text}`; };
  const moveToFirstPage = () => {
    if ((Number(root.dataset.pageNumber) || 1) <= 1) return;
    root.dataset.pageNumber = '1';
    const locationUrl = new URL(location.href); locationUrl.searchParams.set('pageNumber', '1'); history.replaceState(null, '', locationUrl);
    const totalPages = Number(root.dataset.totalPages) || 1;
    const pageText = root.querySelector('.support-inbox-pages>span');
    if (pageText) pageText.textContent = `Page 1 / ${totalPages}`;
    const customerPageText = root.querySelector('.sp-pagination span');
    if (customerPageText) customerPageText.textContent = `Page 1 of ${totalPages}`;
    root.querySelectorAll('.support-inbox-pages a,.sp-pagination a').forEach(link => {
      const url = new URL(link.href, location.origin); url.searchParams.set('pageNumber', '2'); link.href = url;
      if (/previous/i.test(link.textContent)) link.hidden = true;
    });
  };
  const buildUrl = () => {
    const url = new URL(root.dataset.feedUrl, location.origin);
    url.searchParams.set('pageNumber', root.dataset.pageNumber || '1');
    if (form) new FormData(form).forEach((value, key) => { if (key !== 'ticketId') url.searchParams.set(key, value); });
    return url;
  };
  const render = tickets => {
    list.replaceChildren();
    if (!tickets?.length) {
      if (customerMode) {
        const empty = document.createElement('div'); empty.className = 'sp-support-empty';
        const title = document.createElement('h2'); title.textContent = 'No support tickets yet';
        const note = document.createElement('p'); note.textContent = 'Start a conversation with the ShopProject support team when you need help.';
        empty.append(title, note); list.append(empty); return;
      }
      const empty = document.createElement('div'); empty.className = 'support-inbox-empty';
      const icon = document.createElement('span'); icon.setAttribute('aria-hidden', 'true'); icon.textContent = '✓';
      const title = document.createElement('strong'); title.textContent = 'No matching tickets';
      const note = document.createElement('p'); note.textContent = 'Try another search or filter.';
      empty.append(icon, title, note); list.append(empty); return;
    }
    const ticketBase = new URL(root.dataset.ticketUrl || location.pathname, location.origin);
      ticketBase.searchParams.set('pageNumber', root.dataset.pageNumber || '1');
    tickets.forEach(ticket => {
      if (customerMode) {
        const card = document.createElement('article'); card.className = 'sp-support-card';
        const main = document.createElement('div'); main.className = 'sp-support-card-main';
        const subject = document.createElement('a'); subject.className = 'sp-support-subject';
        const customerUrl = new URL(root.dataset.ticketUrl, location.origin); customerUrl.searchParams.set('id', ticket.id); subject.href = customerUrl.toString(); subject.textContent = ticket.subject;
        const metaLine = document.createElement('span'); metaLine.textContent = `${ticket.ticketNumber} · ${ticket.category} · Updated ${new Date(ticket.updatedAt).toLocaleString()}`;
        const preview = document.createElement('span'); preview.className = 'support-ticket-preview'; preview.textContent = ticket.latestMessagePreview || 'No messages yet';
        main.append(subject, metaLine, preview);
        const meta = document.createElement('div'); meta.className = 'sp-support-card-meta';
        const status = document.createElement('span'); status.className = `sp-ticket-status ${ticket.status.toLowerCase().replaceAll(' ', '-')}`; status.textContent = ticket.status === 'Resolved' ? 'Closed' : ticket.status;
        const priority = document.createElement('span'); priority.className = `support-row-priority ${ticket.priority.toLowerCase()}`; priority.textContent = ticket.priority;
        const count = document.createElement('span'); count.textContent = `${ticket.messageCount} ${ticket.messageCount === 1 ? 'message' : 'messages'}`;
        meta.append(status, priority, count);
        if (ticket.unreadCount > 0) { const unread = document.createElement('span'); unread.className = 'support-unread-badge'; unread.textContent = String(ticket.unreadCount); unread.setAttribute('aria-label', `${ticket.unreadCount} unread support replies`); meta.append(unread); }
        card.append(main, meta); list.append(card); return;
      }
      const anchor = document.createElement('a'); anchor.className = `support-ticket-row${Number(ticket.id) === activeId ? ' is-selected' : ''}`;
      anchor.dataset.ticketId = ticket.id; ticketBase.searchParams.set('ticketId', ticket.id);
      if (form) new FormData(form).forEach((value, key) => { if (key !== 'ticketId') ticketBase.searchParams.set(key, value); });
      anchor.href = ticketBase.toString();
      const avatar = document.createElement('span'); avatar.className = 'support-ticket-avatar';
      avatar.textContent = (ticket.customerName || ticket.customerEmail || 'CU').slice(0, 2).toUpperCase();
      const copy = document.createElement('span'); copy.className = 'support-ticket-copy';
      const top = document.createElement('span'); top.className = 'support-ticket-row-top';
      const subject = document.createElement('strong'); subject.textContent = ticket.subject;
      const time = document.createElement('time'); time.textContent = new Date(ticket.updatedAt).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' });
      top.append(subject, time);
      const meta = document.createElement('span'); meta.className = 'support-ticket-row-meta';
      const ident = document.createElement('span'); ident.textContent = `${ticket.ticketNumber} · ${ticket.customerName || ticket.customerEmail || 'Customer'}`;
      const priority = document.createElement('span'); priority.className = `support-row-priority ${ticket.priority.toLowerCase()}`; priority.textContent = ticket.priority;
      const badge = document.createElement('span'); badge.className = `support-row-status ${ticket.status.toLowerCase().replaceAll(' ', '-')}`;
      badge.textContent = ticket.status === 'Resolved' ? 'Closed' : ticket.status; meta.append(ident, priority, badge);
      const preview = document.createElement('span'); preview.className = 'support-ticket-preview'; preview.textContent = ticket.latestMessagePreview || 'No messages yet';
      copy.append(top, meta, preview); anchor.append(avatar, copy);
      if (ticket.unreadCount > 0) {
        const unread = document.createElement('span'); unread.className = 'support-unread-badge'; unread.textContent = String(ticket.unreadCount);
        unread.setAttribute('aria-label', `${ticket.unreadCount} unread customer messages`); anchor.append(unread);
      }
      list.append(anchor);
    });
  };
  const refresh = async () => {
    if (refreshPending) return;
    refreshPending = true;
    try {
      const response = await fetch(buildUrl(), { credentials: 'same-origin', headers: { Accept: 'application/json' } });
      if (response.ok) {
        const data = await response.json(); root.dataset.pageNumber = String(data.pageNumber || 1);
        root.dataset.totalPages = String(data.totalPages || 1); render(data.tickets);
        const totalNode = root.querySelector('[data-inbox-total]'); if (totalNode) totalNode.textContent = String(data.total);
        const subtotalNode = root.querySelector('[data-inbox-subtotal]'); if (subtotalNode) subtotalNode.textContent = String(data.total);
        const pageText = root.querySelector('.support-inbox-pages>span');
        if (pageText) pageText.textContent = `Page ${data.pageNumber} / ${data.totalPages}`;
      }
    } catch { /* The next event or fallback interval will retry. */ }
    finally { refreshPending = false; }
  };
  const startPolling = () => { moveToFirstPage(); if (!timer) timer = setInterval(refresh, 7000); };
  const stopPolling = () => { if (timer) { clearInterval(timer); timer = null; } };
  if (form) form.addEventListener('submit', () => { /* GET navigation updates the feed filters. */ });
  if (!window.signalR) { setConnection('Checking'); startPolling(); return; }
  connection = new signalR.HubConnectionBuilder().withUrl(root.dataset.hubUrl).withAutomaticReconnect().build();
  connection.on('InboxChanged', () => { moveToFirstPage(); refresh(); });
  connection.onreconnecting(() => { setConnection('Reconnecting'); startPolling(); });
  connection.onreconnected(async () => {
    try { await connection.invoke('JoinInbox'); setConnection('Live'); stopPolling(); await refresh(); }
    catch { setConnection('Checking'); startPolling(); }
  });
  connection.onclose(() => { setConnection('Checking'); startPolling(); });
  connection.start().then(() => connection.invoke('JoinInbox')).then(() => { setConnection('Live'); refresh(); })
    .catch(() => { setConnection('Checking'); startPolling(); });
  const detailsToggle = document.querySelector('[data-details-toggle]');
  detailsToggle?.addEventListener('click', () => {
    const expanded = detailsToggle.getAttribute('aria-expanded') === 'true';
    detailsToggle.setAttribute('aria-expanded', String(!expanded)); root.classList.toggle('details-open', !expanded);
  });
  window.addEventListener('pagehide', () => { stopPolling(); if (connection) connection.stop(); }, { once: true });
})();
