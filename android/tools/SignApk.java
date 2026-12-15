import com.android.apksig.ApkSigner;
import com.android.apksig.ApkVerifier;
import com.android.apksig.KeyConfig;
import com.android.apksig.apk.ApkUtils;
import com.android.apksig.internal.zip.LocalFileRecord;
import com.android.apksig.internal.zip.ZipUtils;
import com.android.apksig.util.DataSources;

import java.io.File;
import java.io.RandomAccessFile;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.KeyStore;
import java.security.MessageDigest;
import java.security.PrivateKey;
import java.security.cert.X509Certificate;
import java.util.Arrays;
import java.util.HexFormat;
import java.util.List;

/** JDK 17 source launcher helper for Build.ps1. Runs only on the build host. */
public final class SignApk {
    private static final String ALIAS = "pointrunner";

    public static void main(String[] args) throws Exception {
        KeyStore keys = KeyStore.getInstance("PKCS12");
        PrivateKey key;
        char[] password = System.getenv("POINTRUNNER_STORE_PASS").toCharArray();
        try (var input = Files.newInputStream(Path.of(args[0]))) {
            keys.load(input, password);
            key = (PrivateKey) keys.getKey(ALIAS, password);
            if (key == null) throw new IllegalArgumentException("Missing private key " + ALIAS);
        } finally {
            Arrays.fill(password, '\0');
        }

        var cert = (X509Certificate) keys.getCertificate(ALIAS);
        var config = new ApkSigner.SignerConfig.Builder(ALIAS, new KeyConfig.Jca(key), List.of(cert)).build();
        File output = new File(args[2]);
        new ApkSigner.Builder(List.of(config))
                .setInputApk(new File(args[1]))
                .setOutputApk(output)
                .setAlignmentPreserved(false) // Re-align stored entries after jar added the dex.
                .setV1SigningEnabled(false)
                .setV2SigningEnabled(true)
                .setV3SigningEnabled(true)
                .setV4SigningEnabled(false)
                .build().sign();

        var result = new ApkVerifier.Builder(output).build().verify();
        if (!result.isVerified() || !result.isVerifiedUsingV2Scheme()
                || !result.isVerifiedUsingV3Scheme()
                || !result.getSignerCertificates().equals(List.of(cert))) {
            throw new IllegalStateException("APK verification failed " + result.getAllErrors());
        }
        checkResources(output);
        byte[] digest = MessageDigest.getInstance("SHA-256").digest(cert.getEncoded());
        System.out.println("Verified v2/v3, aligned resources. Signer SHA-256 "
                + HexFormat.of().formatHex(digest));
    }

    // API 30+ requires an uncompressed, four-byte-aligned resource table.
    private static void checkResources(File output) throws Exception {
        try (var file = new RandomAccessFile(output, "r")) {
            var data = DataSources.asDataSource(file);
            var sections = ApkUtils.findZipSections(data);
            for (var entry : ZipUtils.parseZipCentralDirectory(data, sections)) {
                if (!"resources.arsc".equals(entry.getName())) continue;
                var record = LocalFileRecord.getRecord(data, entry, sections.getZipCentralDirectoryOffset());
                long offset = entry.getLocalFileHeaderOffset() + record.getDataStartOffsetInRecord();
                if (record.isDataCompressed() || offset % 4 != 0) {
                    throw new IllegalStateException("Invalid resource table at offset " + offset);
                }
                return;
            }
            throw new IllegalStateException("Missing resources.arsc");
        }
    }
}
