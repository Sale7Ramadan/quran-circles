import 'dart:convert';
import 'dart:io';

import 'package:dio/dio.dart';
import 'package:dio/io.dart';
import 'package:flutter/foundation.dart';

class ApiFailure implements Exception {
  const ApiFailure(
    this.message, {
    this.status,
    this.code,
    this.retryAfter,
    this.notSent = false,
  });
  final String message;
  final int? status;
  final String? code;
  final int? retryAfter;
  final bool notSent;
}

class ApiClient {
  ApiClient(this._http);
  final Dio _http;

  factory ApiClient.configured() {
    const origin = String.fromEnvironment(
      'API_ORIGIN',
      defaultValue: kDebugMode ? 'https://localhost:7143' : '',
    );
    final uri = Uri.tryParse(origin);
    if (uri == null ||
        uri.scheme != 'https' ||
        uri.host.isEmpty ||
        uri.userInfo.isNotEmpty ||
        uri.hasQuery ||
        uri.hasFragment ||
        (uri.path.isNotEmpty && uri.path != '/')) {
      throw const FormatException('Set API_ORIGIN to an HTTPS origin.');
    }
    final dio = Dio(
      BaseOptions(
        baseUrl: '${uri.origin}/api/v1/',
        connectTimeout: const Duration(seconds: 10),
        receiveTimeout: const Duration(seconds: 20),
        sendTimeout: const Duration(seconds: 15),
        followRedirects: false,
      ),
    );
    // Development emulator only: trust the exported public certificate for localhost.
    const certificate = String.fromEnvironment('LOCAL_CERT_DER');
    if (kDebugMode && uri.host == 'localhost' && certificate.isNotEmpty) {
      final context = SecurityContext(withTrustedRoots: true)
        ..setTrustedCertificatesBytes(
          ascii.encode(
            '-----BEGIN CERTIFICATE-----\n$certificate\n-----END CERTIFICATE-----\n',
          ),
        );
      dio.httpClientAdapter = IOHttpClientAdapter(
        createHttpClient: () => HttpClient(context: context),
      );
    }
    return ApiClient(dio);
  }

  Future<dynamic> send(
    String method,
    String path, {
    String? token,
    Object? body,
    CancelToken? cancel,
  }) async {
    if (!RegExp(r'^[a-zA-Z0-9/_-]+$').hasMatch(path) || path.startsWith('/')) {
      throw ArgumentError('Expected a relative API path');
    }
    try {
      final response = await _http.request<dynamic>(
        path,
        data: body,
        cancelToken: cancel,
        options: Options(
          method: method,
          followRedirects: false,
          headers: {
            'X-Client': 'Android',
            if (token != null) 'Authorization': 'Bearer $token',
          },
        ),
      );
      return response.statusCode == 204 ? null : response.data;
    } on DioException catch (error) {
      final response = error.response;
      final payload = response?.data;
      final data = payload is Map ? payload : const {};
      final status = response?.statusCode;
      final seconds = int.tryParse(
        response?.headers.value('retry-after') ?? '',
      );
      final message = switch (status) {
        401 when path == 'auth/login' => 'تحقّق من اسم المستخدم وكلمة المرور.',
        401 => 'انتهت الجلسة. سجّل الدخول مجدداً.',
        429 =>
          seconds == null
              ? 'محاولات كثيرة. حاول لاحقاً.'
              : 'حاول مجدداً بعد $seconds ثانية.',
        409 => 'تغيّرت البيانات. حدّث الصفحة ثم حاول مجدداً.',
        403 => 'ليس لديك صلاحية لتنفيذ هذا الإجراء.',
        null => 'تعذّر الاتصال بالخادم. تحقّق من الشبكة وحاول مجدداً.',
        _ =>
          data['title'] is String
              ? data['title'] as String
              : 'تعذّر إتمام الطلب.',
      };
      throw ApiFailure(
        message,
        status: status,
        code: data['code'] as String?,
        retryAfter: seconds,
        notSent:
            error.type == DioExceptionType.connectionTimeout ||
            error.type == DioExceptionType.badCertificate ||
            (error.type == DioExceptionType.connectionError &&
                error.error is SocketException &&
                (error.error as SocketException).osError?.errorCode != null &&
                const {101, 110, 111, 113, 10061}.contains(
                  (error.error as SocketException).osError?.errorCode,
                )),
      );
    }
  }
}

String explain(Object error) =>
    error is ApiFailure ? error.message : 'تعذّر إتمام العملية. حاول مجدداً.';
