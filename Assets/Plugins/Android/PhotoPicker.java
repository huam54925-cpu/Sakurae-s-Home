package com.pinkcompanion.travel;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.ImageDecoder;
import android.graphics.Matrix;
import android.media.ExifInterface;
import android.net.Uri;
import android.os.Build;
import androidx.activity.ComponentActivity;
import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;

// UnityPlayerGameActivity inherits ComponentActivity. No custom launcher,
// storage permissions, or persistent content URI grants are required.
public final class PhotoPicker {
    public interface Callback { void onPhoto(String file); }
    private static final int MAX_EDGE = 2048;
    private ActivityResultLauncher<String> launcher;

    public static void pick(Activity activity, Callback callback) {
        activity.runOnUiThread(() -> new PhotoPicker().launch(activity, callback));
    }

    private void launch(Activity activity, Callback callback) {
        try {
            Context app = activity.getApplicationContext();
            launcher = ((ComponentActivity)activity).getActivityResultRegistry().register(
                "pink.travel.image", new ActivityResultContracts.GetContent(), uri -> {
                    if (launcher != null) launcher.unregister();
                    if (uri == null) { callback.onPhoto("cancel"); return; }
                    if (!ContentResolver.SCHEME_CONTENT.equals(uri.getScheme())) {
                        callback.onPhoto("error"); return;
                    }
                    new Thread(() -> callback.onPhoto(prepare(app, uri)), "TravelImage").start();
                });
            launcher.launch("image/*");
        } catch (RuntimeException unavailable) {
            if (launcher != null) launcher.unregister();
            callback.onPhoto("error");
        }
    }

    private static String prepare(Context app, Uri uri) {
        File file = null;
        Bitmap photo = null;
        try {
            ContentResolver resolver = app.getContentResolver();
            photo = Build.VERSION.SDK_INT >= 28
                ? ModernDecoder.read(resolver, uri) : legacyDecode(resolver, uri);
            file = File.createTempFile("travel_", ".jpg", app.getCacheDir());
            try (FileOutputStream out = new FileOutputStream(file)) {
                if (!photo.compress(Bitmap.CompressFormat.JPEG, 96, out)) throw new IOException();
            }
            return file.getAbsolutePath();
        } catch (Exception | OutOfMemoryError badImage) {
            if (file != null) file.delete();
            return "error";
        } finally {
            if (photo != null) photo.recycle();
        }
    }

    // Keep API 28 types, including the generated callback signature, out of
    // the class inspected by the Unity JNI bridge on Android 8 devices.
    private static final class ModernDecoder {
        static Bitmap read(ContentResolver resolver, Uri uri) throws IOException {
            // ImageDecoder reads EXIF orientation before the resize.
            return ImageDecoder.decodeBitmap(ImageDecoder.createSource(resolver, uri),
                (decoder, info, src) -> {
                    decoder.setAllocator(ImageDecoder.ALLOCATOR_SOFTWARE);
                    int w = info.getSize().getWidth(), h = info.getSize().getHeight();
                    float scale = MAX_EDGE / (float)Math.max(w, h);
                    if (scale < 1) decoder.setTargetSize(Math.max(1, Math.round(w*scale)),
                                                         Math.max(1, Math.round(h*scale)));
                });
        }
    }

    // Android 8 has no ImageDecoder. Decode sampled pixels, never the full
    // resolution, and handle the mirrored as well as the rotated EXIF cases.
    private static Bitmap legacyDecode(ContentResolver resolver, Uri uri) throws IOException {
        BitmapFactory.Options opts = new BitmapFactory.Options();
        opts.inJustDecodeBounds = true;
        try (InputStream in = resolver.openInputStream(uri)) {
            BitmapFactory.decodeStream(in, null, opts);
        }
        if (opts.outWidth < 1 || opts.outHeight < 1) throw new IOException();
        int orientation = 1;
        try (InputStream in = resolver.openInputStream(uri)) {
            orientation = new ExifInterface(in).getAttributeInt(ExifInterface.TAG_ORIENTATION, 1);
        } catch (IOException missingMetadata) {
            // A valid PNG may not have EXIF.
        }
        opts.inJustDecodeBounds = false;
        opts.inSampleSize = 1;
        while (Math.max(opts.outWidth,opts.outHeight) > (long)MAX_EDGE*opts.inSampleSize)
            opts.inSampleSize *= 2;
        Bitmap raw;
        try (InputStream in = resolver.openInputStream(uri)) {
            raw = BitmapFactory.decodeStream(in, null, opts);
        }
        if (raw == null) throw new IOException();
        Matrix m = new Matrix();
        switch (orientation) {
            case 2: m.setScale(-1,1); break;
            case 3: m.setRotate(180); break;
            case 4: m.setScale(1,-1); break;
            case 5: m.setRotate(90); m.postScale(-1,1); break;
            case 6: m.setRotate(90); break;
            case 7: m.setRotate(-90); m.postScale(-1,1); break;
            case 8: m.setRotate(-90); break;
            default: return raw;
        }
        try {
            return Bitmap.createBitmap(raw, 0, 0, raw.getWidth(), raw.getHeight(), m, true);
        } finally {
            raw.recycle();
        }
    }
}
