mergeInto(LibraryManager.library, {
    ArenaPointerIsLocked: function() {
        return Module['canvas'] && document.pointerLockElement === Module['canvas'] ? 1 : 0;
    },
    ArenaPointerRelease: function() {
        if (Module['canvas'] && document.pointerLockElement === Module['canvas'] && document.exitPointerLock) {
            document.exitPointerLock();
        }
    },
    ArenaPointerCapture: function(enabled) {
        var canvas = Module['canvas'];
        if (!canvas) return;
        if (canvas.__arenaCaptureHandler) {
            canvas.removeEventListener('mousedown', canvas.__arenaCaptureHandler, true);
            canvas.__arenaCaptureHandler = null;
        }
        if (!enabled) return;
        canvas.__arenaCaptureHandler = function(event) {
            if (!event.isTrusted || event.button !== 0 || document.pointerLockElement === canvas) return;
            if (!canvas.requestPointerLock) return;
            try {
                var request = canvas.requestPointerLock();
                if (request && typeof request.catch === 'function') {
                    request.catch(function(error) { console.warn('Survival Arena pointer capture:', error); });
                }
            } catch (error) {
                console.warn('Survival Arena pointer capture:', error);
            }
        };
        canvas.addEventListener('mousedown', canvas.__arenaCaptureHandler, true);
    }
});
