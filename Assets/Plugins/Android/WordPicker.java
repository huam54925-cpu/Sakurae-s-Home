package com.pinkcompanion.words;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.Context;
import android.database.Cursor;
import android.net.Uri;
import android.provider.OpenableColumns;
import androidx.activity.ComponentActivity;
import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.IOException;

public final class WordPicker {
    public interface Callback { void onWords(String path, String name); }
    private static final int LIMIT = 16 * 1024 * 1024;
    private ActivityResultLauncher<String[]> launcher;

    public static void pick(Activity activity, Callback callback) {
        activity.runOnUiThread(() -> new WordPicker().launch(activity, callback));
    }

    private void launch(Activity activity, Callback callback) {
        try {
            Context app = activity.getApplicationContext();
            launcher = ((ComponentActivity)activity).getActivityResultRegistry().register(
                "pink.words.document", new ActivityResultContracts.OpenDocument(), uri -> {
                    if (launcher != null) launcher.unregister();
                    if (uri == null) { callback.onWords("cancel", ""); return; }
                    if (!ContentResolver.SCHEME_CONTENT.equals(uri.getScheme())) {
                        callback.onWords("error", ""); return;
                    }
                    new Thread(() -> copy(app, uri, callback), "WordImport").start();
                });
            // Document providers often serve JSONL under application/octet-stream.
            launcher.launch(new String[]{"*/*"});
        } catch (RuntimeException unavailable) {
            if (launcher != null) launcher.unregister();
            callback.onWords("error", "");
        }
    }

    // The provider's display name is for format detection only; never use it as a file path.
    private static void copy(Context app, Uri uri, Callback callback) {
        File file = null;
        String name = "", result = "error";
        try {
            ContentResolver resolver = app.getContentResolver();
            try (Cursor cursor = resolver.query(uri, new String[]{OpenableColumns.DISPLAY_NAME},
                                                null, null, null)) {
                if (cursor != null && cursor.moveToFirst()) name = cursor.getString(0);
            }
            if (name == null || name.isEmpty()) name = uri.getLastPathSegment();
            if (name == null || name.isEmpty() || name.length() > 512) throw new IOException();
            file = File.createTempFile("words_", ".tmp", app.getCacheDir());
            try (InputStream in = resolver.openInputStream(uri); FileOutputStream out = new FileOutputStream(file)) {
                if (in == null) throw new IOException();
                byte[] buf = new byte[32768];
                int n, total = 0;
                while ((n = in.read(buf)) != -1) {
                    total += n;
                    if (total > LIMIT) { result = "size"; throw new IOException(); }
                    out.write(buf, 0, n);
                }
            }
            result = file.getAbsolutePath();
        } catch (Exception badDocument) {
            if (file != null) file.delete();
            name = "";
        }
        callback.onWords(result, name);
    }
}
