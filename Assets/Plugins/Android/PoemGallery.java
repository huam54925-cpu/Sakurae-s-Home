package com.pinkcompanion.words;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.provider.MediaStore;
import java.io.File;
import java.io.FileInputStream;
import java.io.OutputStream;

public final class PoemGallery {
    // 1 = published, 0 = keep only the app copy, -1 = gallery unavailable.
    public static int publish(Activity activity, String path) {
        if (Build.VERSION.SDK_INT < 29) return 0;
        ContentResolver resolver = activity.getContentResolver();
        ContentValues item = new ContentValues();
        File original = new File(path);
        item.put(MediaStore.Images.Media.DISPLAY_NAME, original.getName());
        item.put(MediaStore.Images.Media.MIME_TYPE, "image/png");
        item.put(MediaStore.Images.Media.RELATIVE_PATH, Environment.DIRECTORY_PICTURES + "/小粉的家");
        item.put(MediaStore.Images.Media.IS_PENDING, 1);
        Uri created = null;
        boolean published = false;
        try {
            created = resolver.insert(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, item);
            if (created == null) return -1;
            try (FileInputStream input = new FileInputStream(original);
                 OutputStream out = resolver.openOutputStream(created, "w")) {
                if (out == null) return -1;
                byte[] buffer = new byte[32768];
                for (int n; (n = input.read(buffer)) != -1;) out.write(buffer, 0, n);
            }
            item.clear();
            item.put(MediaStore.Images.Media.IS_PENDING, 0);
            published = resolver.update(created, item, null, null) > 0;
            return published ? 1 : -1;
        } catch (Exception unavailable) {
            return -1;
        } finally {
            if (created != null && !published) {
                try { resolver.delete(created, null, null); } catch (RuntimeException ignored) {}
            }
        }
    }
}
