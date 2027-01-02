import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:go_router/go_router.dart';
import 'package:provider/provider.dart';
import 'core/network/api_client.dart';
import 'core/network/session_api.dart';
import 'features/study/views/study_home.dart';
import 'features/study/services/study_api.dart';
import 'features/study/repositories/study_repository.dart';
import 'features/inbox/services/inbox_api.dart';
import 'features/inbox/repositories/inbox_repository.dart';
import 'core/storage/session_store.dart';
import 'features/auth/repositories/auth_repository.dart';
import 'features/auth/services/auth_api.dart';
import 'features/auth/viewmodels/auth_view_model.dart';
import 'features/auth/views/login_screen.dart';
import 'features/account/repositories/account_repository.dart';
import 'features/account/services/account_api.dart';
import 'features/account/viewmodels/password_view_model.dart';
import 'features/account/viewmodels/sessions_view_model.dart';
import 'features/account/views/account_screen.dart';
import 'features/account/views/password_screen.dart';
import 'features/account/views/sessions_screen.dart';
import 'features/devices/repositories/device_repository.dart';
import 'features/devices/services/messaging_service.dart';
import 'features/devices/services/device_api.dart';
import 'features/library/repositories/library_repository.dart';
import 'features/library/services/library_api.dart';
import 'features/library/viewmodels/categories_view_model.dart';
import 'features/library/views/categories_screen.dart';
import 'features/prayer_times/repositories/prayer_times_repository.dart';
import 'features/prayer_times/services/prayer_times_api.dart';
import 'shared/theme/app_theme.dart';

class QuranApp extends StatefulWidget {
  const QuranApp({
    super.key,
    required this.client,
    required this.store,
    this.messaging,
  });
  final ApiClient client;
  final SessionStore store;
  final MessagingService? messaging;
  @override
  State<QuranApp> createState() => _AppState();
}

class _AppState extends State<QuranApp> {
  late final authRepo = AuthRepository(AuthApi(widget.client), widget.store);
  late final auth = AuthViewModel(
    authRepo,
    DeviceRepository(authRepo, DeviceApi(widget.client), widget.messaging),
  );
  late final session = SessionApi(widget.client, authRepo);
  late final library = LibraryRepository(LibraryApi(widget.client));
  late final account = AccountRepository(AccountApi(widget.client), authRepo);
  late final AppLifecycleListener lifecycle;
  @override
  void initState() {
    super.initState();
    lifecycle = AppLifecycleListener(onResume: auth.resume);
    auth.restore();
  }

  late final router = GoRouter(
    initialLocation: '/loading',
    refreshListenable: auth,
    redirect: (context, state) {
      final path = state.uri.path;
      if (auth.phase == Phase.leaving || auth.phase == Phase.restoring) {
        return path == '/loading' ? null : '/loading';
      }
      if (path == '/library') return null;
      if (auth.phase != Phase.signedIn) {
        return path == '/login' ? null : '/login';
      }
      if (path == '/login' ||
          path == '/loading' ||
          path == '/' ||
          (auth.account!.role.isAdmin && path != '/account')) {
        return auth.account!.role.isAdmin ? '/account' : '/home';
      }
      return null;
    },
    routes: [
      GoRoute(path: '/', redirect: (_, _) => '/login'),
      GoRoute(
        path: '/loading',
        builder: (_, _) => const Scaffold(
          body: Center(
            child: CircularProgressIndicator(
              semanticsLabel: 'جارٍ تحميل الجلسة',
            ),
          ),
        ),
      ),
      GoRoute(path: '/home', builder: (_, _) => const StudyHome()),
      GoRoute(path: '/login', builder: (_, _) => const LoginScreen()),
      GoRoute(path: '/account', builder: (_, _) => const AccountScreen()),
      GoRoute(
        path: '/sessions',
        builder: (_, _) => ChangeNotifierProvider(
          create: (_) => SessionsViewModel(account)..load(),
          child: const SessionsScreen(),
        ),
      ),
      GoRoute(
        path: '/password',
        builder: (_, _) => ChangeNotifierProvider(
          create: (_) => PasswordViewModel(account, auth),
          child: const PasswordScreen(),
        ),
      ),
      GoRoute(
        path: '/library',
        builder: (_, _) => ChangeNotifierProvider(
          create: (_) => CategoriesViewModel(library)..load(),
          child: const CategoriesScreen(),
        ),
      ),
    ],
  );
  @override
  void dispose() {
    lifecycle.dispose();
    router.dispose();
    auth.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => MultiProvider(
    providers: [
      ChangeNotifierProvider.value(value: auth),
      Provider.value(value: session),
      Provider.value(value: library),
      Provider(
        create: (_) => PrayerTimesRepository(PrayerTimesApi(widget.client)),
      ),
      Provider<FirebaseDevices?>.value(
        value: widget.messaging is FirebaseDevices
            ? widget.messaging as FirebaseDevices
            : null,
      ),
      Provider(create: (_) => StudyRepository(StudyApi(session))),
      Provider(create: (_) => InboxRepository(InboxApi(session))),
    ],
    child: MaterialApp.router(
      title: 'حلقات القرآن',
      routerConfig: router,
      theme: appTheme(),
      debugShowCheckedModeBanner: false,
      locale: const Locale('ar'),
      supportedLocales: const [Locale('ar')],
      localizationsDelegates: GlobalMaterialLocalizations.delegates,
    ),
  );
}
