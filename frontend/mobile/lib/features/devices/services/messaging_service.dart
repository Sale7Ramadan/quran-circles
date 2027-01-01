import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';

abstract interface class MessagingService {
  Future<bool> allowed({required bool ask});
  Stream<String> get registrations;
  Future<void> register();
  Future<void> unregister();
}

class FirebaseDevices implements MessagingService {
  static const _project = String.fromEnvironment('FIREBASE_PROJECT_ID');
  static const _sender = String.fromEnvironment('FIREBASE_SENDER_ID');
  static const _app = String.fromEnvironment('FIREBASE_APP_ID');
  static const _key = String.fromEnvironment('FIREBASE_API_KEY');
  static bool get configured =>
      [_project, _sender, _app, _key].every((s) => s.isNotEmpty);

  Future<void>? _ready;
  Future<void> get ready => _ready ??= _init().catchError((Object error) {
    _ready = null;
    throw error;
  });
  Stream<Object?> get foreground => FirebaseMessaging.onMessage;
  Stream<Object?> get openedIds => FirebaseMessaging.onMessageOpenedApp.map(
    (event) => event.data['notificationId'],
  );
  Future<Object?> initialId() async =>
      (await FirebaseMessaging.instance.getInitialMessage())
          ?.data['notificationId'];
  Future<void> _init() async {
    if (Firebase.apps.isEmpty) {
      await Firebase.initializeApp(
        options: const FirebaseOptions(
          apiKey: _key,
          appId: _app,
          messagingSenderId: _sender,
          projectId: _project,
        ),
      );
    }
    await FirebaseMessaging.instance.setAutoInitEnabled(false);
  }

  @override
  Future<bool> allowed({required bool ask}) async {
    await ready;
    final messaging = FirebaseMessaging.instance;
    final settings = ask
        ? await messaging.requestPermission()
        : await messaging.getNotificationSettings();
    return settings.authorizationStatus == AuthorizationStatus.authorized;
  }

  @override
  Stream<String> get registrations => FirebaseMessaging.instance.onRegistered;
  @override
  Future<void> register() => FirebaseMessaging.instance.register();
  @override
  Future<void> unregister() async {
    await ready;
    await FirebaseMessaging.instance.unregister();
  }
}
