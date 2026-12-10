// Unity's Web player keeps Application.persistentDataPath in an in-memory file system backed by the browser's
// IndexedDB. With this option, every file write (save.json) is copied to IndexedDB straight away, so coins and
// settings survive a page reload. Without it, a write may only reach IndexedDB later, or not at all.
// Unity reads this flag when it mounts the file system (in preRun), after this pre-js file has run.
Module['autoSyncPersistentDataPath'] = true;
