import 'dart:convert';

import 'package:flutter/services.dart';

const prayerGovernorates = {
  'DI': 'دمشق',
  'RD': 'ريف دمشق',
  'HL': 'حلب',
  'HI': 'حمص',
  'HM': 'حماة',
  'LA': 'اللاذقية',
  'ID': 'إدلب',
  'HA': 'الحسكة',
  'DY': 'دير الزور',
  'TA': 'طرطوس',
  'RA': 'الرقة',
  'DR': 'درعا',
  'SU': 'السويداء',
  'QU': 'القنيطرة',
};

const prayerBoundariesAsset = 'assets/prayer-times/syria-adm1.geojson';

class PrayerLocation {
  const PrayerLocation();
  static const _channel = MethodChannel('quran_circles/prayer_location');

  Future<String?> savedGovernorate() =>
      _invoke(() => _channel.invokeMethod<String>('selected'));

  Future<void> saveGovernorate(String? code) async {
    await _invoke(
      () => _channel.invokeMethod<void>('select', {'governorate': code}),
    );
  }

  Future<String?> locate({required bool retry}) async {
    final point = await _invoke(
      () => _channel.invokeMapMethod<String, num>('locate', {'retry': retry}),
    );
    final latitude = point?['latitude'];
    final longitude = point?['longitude'];
    if (latitude == null || longitude == null) return null;
    final data = await rootBundle.load(prayerBoundariesAsset);
    final geoJson = utf8.decode(
      data.buffer.asUint8List(data.offsetInBytes, data.lengthInBytes),
    );
    return governorateAt(geoJson, latitude, longitude);
  }

  static Future<T?> _invoke<T>(Future<T?> Function() call) async {
    try {
      return await call();
    } on PlatformException {
      return null;
    } on MissingPluginException {
      return null;
    }
  }
}

String? governorateAt(String geoJson, num latitude, num longitude) {
  final parsed = jsonDecode(geoJson) as Map<String, dynamic>;
  for (final feature in parsed['features'] as List) {
    final geometry = feature['geometry'];
    final coordinates = geometry['coordinates'] as List;
    final polygons = geometry['type'] == 'Polygon'
        ? [coordinates]
        : coordinates;
    for (final polygon in polygons.cast<List>()) {
      if (_inside(polygon.first as List, latitude, longitude) &&
          !polygon
              .skip(1)
              .any((hole) => _inside(hole as List, latitude, longitude))) {
        final iso = feature['properties']['shapeISO'] as String;
        return iso.substring(4);
      }
    }
  }
  return null;
}

bool _inside(List ring, num lat, num lon) {
  var inside = false;
  for (var i = 0, j = ring.length - 1; i < ring.length; j = i++) {
    final [x as num, y as num] = ring[i] as List;
    final [lastX as num, lastY as num] = ring[j] as List;
    if ((y > lat) != (lastY > lat) &&
        lon < (lastX - x) * (lat - y) / (lastY - y) + x) {
      inside = !inside;
    }
  }
  return inside;
}
