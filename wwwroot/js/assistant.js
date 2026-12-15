// EventSphere Assistant widget: asks the server, renders live event cards.
(function () {
    var btn = document.getElementById('esAssistantBtn');
    var panel = document.getElementById('esAssistantPanel');
    if (!btn || !panel) return;
    var body = document.getElementById('esAssistantBody');
    var form = document.getElementById('esAssistantForm');
    var input = document.getElementById('esAssistantInput');
    var token = form.querySelector('input[name="__RequestVerificationToken"]').value;
    var greeted = false;

    function scrollDown() { body.scrollTop = body.scrollHeight; }
    function addMsg(text, who) {
        var d = document.createElement('div');
        d.className = 'es-msg ' + who; d.textContent = text;
        body.appendChild(d); scrollDown(); return d;
    }
    function addChips(items) {
        var wrap = document.createElement('div'); wrap.className = 'es-chips';
        (items || []).forEach(function (s) {
            var c = document.createElement('button');
            c.type = 'button'; c.className = 'es-chip'; c.textContent = s;
            c.addEventListener('click', function () { ask(s); });
            wrap.appendChild(c);
        });
        if (wrap.children.length) { body.appendChild(wrap); scrollDown(); }
    }
    function addEvent(e) {
        var a = document.createElement('a');
        a.className = 'es-event-card'; a.href = e.url;
        var seats = (e.seatsLeft === null || e.seatsLeft === undefined) ? '' :
            (e.seatsLeft > 0 ? ' · ' + e.seatsLeft + ' seats left' : ' · Full (waitlist)');
        a.innerHTML = '<strong></strong><span class="es-meta"></span><span class="es-fee"></span>';
        a.querySelector('strong').textContent = e.title;
        a.querySelector('.es-meta').textContent = e.date + ' · ' + e.venue + ' · ' + e.category + seats;
        a.querySelector('.es-fee').textContent = e.fee;
        body.appendChild(a); scrollDown();
    }
    function ask(question) {
        if (!question.trim()) return;
        addMsg(question, 'user');
        input.value = '';
        var send = form.querySelector('button[type="submit"]');
        send.disabled = true;
        var typing = addMsg('Searching live events…', 'bot');
        fetch('/Assistant/Ask', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify({ question: question })
        }).then(function (r) {
            if (!r.ok) throw new Error('Request failed');
            return r.json();
        }).then(function (data) {
            typing.textContent = data.answer;
            (data.events || []).forEach(addEvent);
            addChips(data.suggestions);
            scrollDown();
        }).catch(function () {
            typing.textContent = 'Sorry, I could not reach the server. Please try again, or browse the Events page.';
        }).finally(function () { send.disabled = false; input.focus(); });
    }
    btn.addEventListener('click', function () {
        panel.classList.add('open'); btn.style.display = 'none';
        if (!greeted) {
            greeted = true;
            addMsg('Assalam-o-Alaikum! I am the EventSphere Assistant. Ask me about upcoming or free events, a topic like AI, or how registration works.', 'bot');
            addChips(['What events are coming up?', 'Show free events', 'How do I register?', 'AI workshop']);
        }
        input.focus();
    });
    document.getElementById('esAssistantClose').addEventListener('click', function () {
        panel.classList.remove('open'); btn.style.display = 'flex';
    });
    form.addEventListener('submit', function (ev) { ev.preventDefault(); ask(input.value); });
})();
