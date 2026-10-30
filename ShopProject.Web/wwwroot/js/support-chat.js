(() => {
  const root = document.querySelector('[data-support-chat]');
  if (!root) return;
  const thread = root.querySelector('[data-chat-thread]');
  const form = root.querySelector('[data-chat-form]');
  const status = document.querySelector('[data-connection-status]');
  const ticketId = root.dataset.ticketId;
  let lastId = Math.max(0, ...Array.from(thread.querySelectorAll('[data-message-id]'), x => Number(x.dataset.messageId) || 0));
  let stickToBottom = true, pollTimer, connection;
  const isAdmin = root.dataset.admin === 'true';
  const readSent = new Set(), readPending = new Set();
  thread.scrollTop = thread.scrollHeight;
  thread.addEventListener('scroll', () => {
    stickToBottom = thread.scrollHeight - thread.scrollTop - thread.clientHeight < 90;
    markVisibleMessages();
  });
  const showStatus = text => {
    if (!status) return;
    const indicator = status.querySelector('i');
    status.textContent = text;
    if (indicator) status.prepend(indicator);
    status.dataset.connectionState = text === 'Live' ? 'live' : text.startsWith('Reconnecting') ? 'reconnecting' : 'fallback';
  };
  const updateTicket = data => {
    if (!data) return;
    document.querySelectorAll('[data-ticket-status]').forEach(el => {
      const base = el.className.split(' ')[0];
      el.textContent = data.status === 'Resolved' ? 'Closed' : data.status;
      el.className = `${base} ${data.status.toLowerCase().replaceAll(' ', '-')}`;
    });
    document.querySelectorAll('[data-ticket-updated]').forEach(el => { el.textContent = new Date(data.updatedAt).toLocaleString(); });
    document.querySelectorAll('[data-ticket-priority]').forEach(el => { if (data.priority) { el.textContent = data.priority; el.className = `support-priority ${data.priority.toLowerCase()}`; } });
    if (data.status === 'Resolved' && form && root.dataset.canReply === 'true') {
      form.remove();
      const closed = document.createElement('div'); closed.className = 'chat-closed'; closed.setAttribute('role', 'status');
      const title = document.createElement('strong'); title.textContent = isAdmin ? 'This ticket is closed.' : 'This conversation is resolved.';
      const note = document.createElement('span'); note.textContent = isAdmin
        ? 'Reopen the ticket from the controls to reply.'
        : 'Replies are closed. Create a new ticket if you need further help.';
      closed.append(title, note); form.insertAdjacentElement('afterend', closed);
    }
  };
  const createArticle = (item, grouped, unread = false) => {
    const article = document.createElement('article');
    article.className = `chat-message ${item.isStaff ? 'from-staff' : 'from-customer'}${grouped ? ' is-grouped' : ''}${unread ? ' is-unread' : ''}`;
    article.dataset.messageId = String(item.id);
    const avatar = document.createElement('div'); avatar.className = 'chat-avatar'; avatar.setAttribute('aria-hidden', 'true'); avatar.textContent = item.isStaff ? 'SP' : 'CU';
    const main = document.createElement('div'); main.className = 'chat-message-main';
    const head = document.createElement('header'); const sender = document.createElement('strong'); sender.textContent = item.sender;
    const time = document.createElement('time'); time.dateTime = item.createdAt; time.textContent = new Date(item.createdAt).toLocaleString(); head.append(sender, time);
    const bubble = document.createElement('div'); bubble.className = 'chat-bubble';
    if (unread || item.isUnread) { article.classList.add('is-unread'); const marker = document.createElement('span'); marker.className = 'chat-unread-marker'; marker.textContent = 'Unread'; bubble.append(marker); }
    if (item.body) { const p = document.createElement('p'); p.textContent = item.body; bubble.append(p); }
    if (item.attachments?.length) {
      const images = document.createElement('div'); images.className = 'chat-images';
      item.attachments.forEach(file => {
        const button = document.createElement('button'); button.type = 'button'; button.className = 'chat-image'; button.dataset.lightbox = file.url;
        button.setAttribute('aria-label', `View attachment ${file.name}`);
        const img = document.createElement('img'); img.src = file.url; img.alt = file.name; img.loading = 'lazy'; button.append(img); images.append(button);
      });
      bubble.append(images);
    }
    main.append(head, bubble); article.append(avatar, main);
    return article;
  };
  const normalizeGroups = () => {
    const messages = Array.from(thread.querySelectorAll('[data-message-id]'));
    messages.forEach((message, index) => {
      const staff = message.classList.contains('from-staff');
      const previous = messages[index - 1];
      const next = messages[index + 1];
      message.classList.toggle('is-grouped', Boolean(previous && previous.classList.contains(staff ? 'from-staff' : 'from-customer')));
      message.classList.toggle('is-group-end', !next || !next.classList.contains(staff ? 'from-staff' : 'from-customer'));
    });
  };
  normalizeGroups();
  const append = item => {
    const id = Number(item?.id);
    if (!id || id <= lastId) return;
    const shouldStick = stickToBottom;
    const incoming = Boolean(item.isStaff) !== isAdmin;
    const unread = item.isUnread === undefined ? incoming : Boolean(item.isUnread);
    const previous = thread.lastElementChild;
    const grouped = previous && previous.classList.contains(item.isStaff ? 'from-staff' : 'from-customer');
    lastId = id;
    thread.append(createArticle(item, grouped, unread));
    normalizeGroups();
    if (shouldStick) thread.scrollTop = thread.scrollHeight;
    if (incoming && shouldStick) requestAnimationFrame(markVisibleMessages);
  };
  const markRead = async ids => {
    const token = root.dataset.readToken || form?.querySelector('[name="__RequestVerificationToken"]')?.value;
    const candidates = ids.filter(id => !readSent.has(id) && !readPending.has(id));
    if (!root.dataset.readUrl || !token || !candidates.length || document.visibilityState !== 'visible') return;
    candidates.forEach(id => readPending.add(id));
    try {
      const response = await fetch(root.dataset.readUrl, { method: 'POST', credentials: 'same-origin', headers: { RequestVerificationToken: token, Accept: 'application/json', 'Content-Type': 'application/json' }, body: JSON.stringify(candidates) });
      if (response.ok) candidates.forEach(id => {
        readSent.add(id); const message = thread.querySelector(`[data-message-id="${id}"]`);
        message?.classList.remove('is-unread'); message?.querySelector('.chat-unread-marker')?.remove();
      });
    }
    catch { /* A later viewport check retries failed receipts. */ }
    finally { candidates.forEach(id => readPending.delete(id)); }
  };
  const markVisibleMessages = () => {
    if (document.visibilityState !== 'visible') return;
    const bounds = thread.getBoundingClientRect();
    const incomingSide = isAdmin ? 'from-customer' : 'from-staff';
    const ids = Array.from(thread.querySelectorAll(`.chat-message.${incomingSide}`)).filter(message => {
      const rect = message.getBoundingClientRect();
      return rect.bottom > bounds.top && rect.top < bounds.bottom;
    }).map(message => Number(message.dataset.messageId));
    markRead(ids);
  };
  const refresh = async () => {
    try {
      const separator = root.dataset.pollUrl.includes('?') ? '&' : '?';
      const response = await fetch(`${root.dataset.pollUrl}${separator}after=${lastId}`, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
      if (!response.ok) return;
      const data = await response.json(); data.messages.forEach(append); updateTicket(data);
    } catch { /* The next fallback poll retries. */ }
  };
  const startPolling = () => { if (!pollTimer) pollTimer = setInterval(refresh, 5000); };
  requestAnimationFrame(markVisibleMessages);
  if (window.signalR) {
    connection = new signalR.HubConnectionBuilder().withUrl(root.dataset.hubUrl).withAutomaticReconnect().build();
    connection.on('MessageReceived', append);
    connection.on('TicketUpdated', updateTicket);
    connection.onreconnecting(() => { showStatus('Reconnecting…'); startPolling(); });
    connection.onreconnected(async () => {
      try {
        await connection.invoke('JoinTicket', Number(ticketId)); await refresh();
        showStatus('Live'); if (pollTimer) { clearInterval(pollTimer); pollTimer = null; }
      } catch { showStatus('Checking every 5 seconds'); startPolling(); }
    });
    connection.onclose(() => { showStatus('Live updates unavailable · checking every 5 seconds'); startPolling(); });
    connection.start().then(() => connection.invoke('JoinTicket', Number(ticketId))).then(() => showStatus('Live')).catch(() => {
      showStatus('Live updates unavailable · checking every 5 seconds'); startPolling();
    });
  } else { showStatus('Checking for new replies…'); startPolling(); }

  const historyButton = root.querySelector('[data-load-older]');
  historyButton?.addEventListener('click', async () => {
    const first = thread.querySelector('[data-message-id]');
    if (!first || !root.dataset.historyUrl) return;
    const beforeHeight = thread.scrollHeight, before = Number(first.dataset.messageId);
    historyButton.disabled = true; historyButton.textContent = 'Loading…';
    try {
      const url = new URL(root.dataset.historyUrl, location.origin); url.searchParams.set('before', String(before));
      const response = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
      if (!response.ok) throw new Error('Earlier messages could not be loaded.');
      const data = await response.json();
      let previousStaff = null;
      data.messages.forEach(item => {
        const grouped = previousStaff === Boolean(item.isStaff);
        const message = createArticle(item, grouped, item.isUnread);
        thread.insertBefore(message, first); previousStaff = Boolean(item.isStaff);
      });
      if (data.messages.length) {
        normalizeGroups();
        thread.scrollTop += thread.scrollHeight - beforeHeight;
        requestAnimationFrame(markVisibleMessages);
      }
      if (!data.hasMore) historyButton.remove();
      else { historyButton.disabled = false; historyButton.textContent = 'Load earlier messages'; }
    } catch (error) { historyButton.disabled = false; historyButton.textContent = error.message; }
  });
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') markVisibleMessages();
  });

  if (form) {
    const input = form.querySelector('[data-image-input]'), previews = form.querySelector('[data-previews]');
    const textarea = form.querySelector('textarea'), send = form.querySelector('[data-send]'), error = form.querySelector('[data-chat-error]');
    const attachmentCount = form.querySelector('[data-attachment-count]');
    const progress = form.querySelector('[data-upload-progress]'), progressBar = progress?.querySelector('span');
    const attachLabel = form.querySelector('.chat-attach');
    let files = [];
    const resizeTextarea = () => { textarea.style.height = 'auto'; textarea.style.height = `${Math.min(textarea.scrollHeight, 160)}px`; };
    textarea.addEventListener('input', resizeTextarea);
    if (attachLabel) attachLabel.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); input.click(); } });
    const renderPreviews = () => {
      previews.querySelectorAll('img').forEach(img => URL.revokeObjectURL(img.src)); previews.replaceChildren();
      files.forEach((file, index) => {
        const wrap = document.createElement('span'); wrap.className = 'chat-preview';
        const img = document.createElement('img'); img.src = URL.createObjectURL(file); img.alt = `Selected image: ${file.name}`;
        const remove = document.createElement('button'); remove.type = 'button'; remove.textContent = '×'; remove.setAttribute('aria-label', `Remove ${file.name}`);
        remove.addEventListener('click', () => { files.splice(index, 1); renderPreviews(); });
        wrap.append(img, remove); previews.append(wrap);
      });
      if (attachmentCount) attachmentCount.textContent = `${files.length} / 4 images`;
    };
    input.addEventListener('change', () => {
      error.textContent = '';
      for (const file of Array.from(input.files)) {
        if (!/^image\/(jpeg|png|webp)$/.test(file.type) || file.size <= 0 || file.size > 5 * 1024 * 1024) { error.textContent = 'Choose JPEG, PNG or WebP images smaller than 5 MB.'; continue; }
        if (files.length >= 4) { error.textContent = 'You can attach up to four images.'; break; }
        files.push(file);
      }
      input.value = ''; renderPreviews();
    });
    const submit = () => {
      if (send.disabled) return;
      const message = textarea.value.trim();
      if (!message && !files.length) { error.textContent = 'Write a reply or attach an image.'; return; }
      send.disabled = true; send.setAttribute('aria-busy', 'true'); error.textContent = '';
      if (progress) progress.hidden = false; if (progressBar) progressBar.style.width = '8%';
      const body = new FormData(form); body.set('message', message); files.forEach(file => body.append('images', file));
      const request = new XMLHttpRequest(); request.open('POST', root.dataset.sendUrl); request.withCredentials = true;
      request.setRequestHeader('RequestVerificationToken', body.get('__RequestVerificationToken')); request.setRequestHeader('Accept', 'application/json');
      request.upload.addEventListener('progress', event => { if (event.lengthComputable && progressBar) progressBar.style.width = `${Math.max(8, Math.round(event.loaded / event.total * 100))}%`; });
      request.addEventListener('load', () => {
        let data;
        try { data = JSON.parse(request.responseText); } catch { data = {}; }
        if (request.status < 200 || request.status >= 300 || !data.message) { error.textContent = data.error || 'Your reply could not be sent. Please try again.'; return; }
        append(data.message); updateTicket(data); textarea.value = ''; resizeTextarea(); files = []; renderPreviews();
      });
      request.addEventListener('error', () => { error.textContent = 'Connection issue. Your draft and attachments are still here; please try again.'; });
      request.addEventListener('loadend', () => { send.disabled = false; send.removeAttribute('aria-busy'); if (progress) progress.hidden = true; if (progressBar) progressBar.style.width = '0'; textarea.focus(); });
      request.send(body);
    };
    form.addEventListener('submit', event => { event.preventDefault(); submit(); });
    textarea.addEventListener('keydown', event => { if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) { event.preventDefault(); submit(); } });
  }
  const dialog = document.querySelector('[data-lightbox-dialog]');
  if (dialog) {
    const image = dialog.querySelector('img');
    const previousButton = dialog.querySelector('[data-lightbox-prev]');
    const nextButton = dialog.querySelector('[data-lightbox-next]');
    const count = dialog.querySelector('[data-lightbox-count]');
    let lightboxItems = [], lightboxIndex = 0;
    const showLightboxImage = () => {
      const button = lightboxItems[lightboxIndex]; if (!button) return;
      image.src = button.dataset.lightbox; image.alt = button.querySelector('img')?.alt || 'Ticket attachment preview';
      if (count) count.textContent = `${lightboxIndex + 1} / ${lightboxItems.length}`;
      if (previousButton) previousButton.disabled = lightboxItems.length < 2;
      if (nextButton) nextButton.disabled = lightboxItems.length < 2;
    };
    document.addEventListener('click', event => {
      const button = event.target.closest('[data-lightbox]');
      if (button) {
        lightboxItems = Array.from(thread.querySelectorAll('[data-lightbox]'));
        lightboxIndex = lightboxItems.indexOf(button); showLightboxImage(); dialog.showModal();
      }
    });
    dialog.querySelector('[data-lightbox-close]').addEventListener('click', () => dialog.close());
    previousButton?.addEventListener('click', () => { lightboxIndex = (lightboxIndex - 1 + lightboxItems.length) % lightboxItems.length; showLightboxImage(); });
    nextButton?.addEventListener('click', () => { lightboxIndex = (lightboxIndex + 1) % lightboxItems.length; showLightboxImage(); });
    dialog.addEventListener('keydown', event => {
      if (event.key === 'ArrowLeft' && lightboxItems.length > 1) { lightboxIndex = (lightboxIndex - 1 + lightboxItems.length) % lightboxItems.length; showLightboxImage(); }
      if (event.key === 'ArrowRight' && lightboxItems.length > 1) { lightboxIndex = (lightboxIndex + 1) % lightboxItems.length; showLightboxImage(); }
    });
    dialog.addEventListener('click', event => { if (event.target === dialog) dialog.close(); });
    dialog.addEventListener('close', () => { image.removeAttribute('src'); lightboxItems = []; });
  }
  window.addEventListener('pagehide', () => { if (pollTimer) clearInterval(pollTimer); if (connection) connection.stop(); }, { once: true });
})();
