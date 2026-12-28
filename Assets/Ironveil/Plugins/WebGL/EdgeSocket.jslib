mergeInto(LibraryManager.library, {
  EdgeOpen: function (address, hello) {
    var request = UTF8ToString(hello);
    var state = { queue: [] };
    Module.edgeState = state;
    function fail() {
      if (!state.failed) state.queue.push(JSON.stringify({error:"Connection lost. Try again or play locally."}));
      state.failed = true;
    }
    try {
      var ws = state.ws = new WebSocket(UTF8ToString(address));
      ws.onopen = function () { ws.send(request); };
      ws.onmessage = function (event) {
        if (state.queue.length > 5) state.queue.shift();
        state.queue.push(event.data);
      };
      ws.onerror = ws.onclose = fail;
    } catch (e) { fail(); }
  },
  EdgeSend: function (pointer) {
    var s = Module.edgeState;
    if (s && s.ws && s.ws.readyState === 1) s.ws.send(UTF8ToString(pointer));
  },
  EdgePoll: function () {
    var s = Module.edgeState;
    if (!s || !s.queue.length) return 0;
    var msg = s.queue.shift();
    var size = lengthBytesUTF8(msg) + 1;
    var ptr = _malloc(size);
    stringToUTF8(msg, ptr, size);
    return ptr;
  },
  EdgeClose: function () {
    var s = Module.edgeState;
    Module.edgeState = null;
    if (s && s.ws) s.ws.close();
  }
});
