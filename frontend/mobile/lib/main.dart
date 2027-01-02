import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'app.dart';
import 'core/network/api_client.dart';
import 'core/storage/session_store.dart';
import 'features/devices/services/messaging_service.dart';

void main() {
  WidgetsFlutterBinding.ensureInitialized();
  LicenseRegistry.addLicense(() async* {
    yield LicenseEntryWithLineBreaks([
      'IBM Plex Sans Arabic',
    ], await rootBundle.loadString('assets/fonts/OFL.txt'));
    yield LicenseEntryWithLineBreaks([
      'geoBoundaries — Syria ADM1',
    ], await rootBundle.loadString('assets/prayer-times/ATTRIBUTION.txt'));
  });
  try {
    runApp(
      QuranApp(
        client: ApiClient.configured(),
        store: SecureSessionStore(),
        messaging: FirebaseDevices.configured ? FirebaseDevices() : null,
      ),
    );
  } catch (_) {
    runApp(
      const MaterialApp(
        home: Scaffold(
          body: Center(
            child: Text(
              'تعذّر تحميل إعدادات الاتصال الآمن.',
              textDirection: TextDirection.rtl,
            ),
          ),
        ),
      ),
    );
  }
}
