mergeInto(LibraryManager.library, {
  WakeLock_Request: function () {
    if ('wakeLock' in navigator) {
      navigator.wakeLock.request('screen')
        .then(function(lock) {
          window.wakeLock = lock;
          console.log("Wake Lock acquired");
          lock.addEventListener('release', () => {
            console.log('Wake Lock was released');
          });
        })
        .catch(function(err) {
          console.error("Wake Lock request failed:", err);
        });
    } else {
      console.warn("Wake Lock API not supported");
    }
  },

  WakeLock_Release: function () {
    if (window.wakeLock) {
      window.wakeLock.release()
        .then(() => {
          console.log("Wake Lock released");
          window.wakeLock = null;
        });
    }
  }
});