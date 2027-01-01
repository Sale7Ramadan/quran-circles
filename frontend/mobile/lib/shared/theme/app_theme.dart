import 'package:flutter/material.dart';

const pine = Color(0xff124d40);
const ink = Color(0xff193d35);
const paper = Color(0xfff8f7f1);
const muted = Color(0xff536861);
const gold = Color(0xffb68c43);
const line = Color(0xffd9dfd7);

ThemeData appTheme() {
  final colors = ColorScheme.fromSeed(
    seedColor: pine,
    primary: pine,
    surface: paper,
  );
  final base = ThemeData(
    useMaterial3: true,
    colorScheme: colors,
    fontFamily: 'PlexArabic',
  );
  OutlineInputBorder border(Color c) => OutlineInputBorder(
    borderRadius: BorderRadius.circular(12),
    borderSide: BorderSide(color: c),
  );
  return base.copyWith(
    scaffoldBackgroundColor: paper,
    textTheme: base.textTheme.apply(bodyColor: ink, displayColor: ink),
    appBarTheme: const AppBarTheme(
      backgroundColor: paper,
      foregroundColor: ink,
      centerTitle: false,
      scrolledUnderElevation: 0,
      titleTextStyle: TextStyle(
        color: ink,
        fontFamily: 'PlexArabic',
        fontSize: 20,
        fontWeight: FontWeight.w600,
      ),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: Colors.white,
      enabledBorder: border(line),
      focusedBorder: border(pine),
      border: border(line),
      errorBorder: border(colors.error),
      focusedErrorBorder: border(colors.error),
      contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 16),
      prefixIconColor: muted,
      suffixIconColor: pine,
      hintStyle: const TextStyle(color: muted, fontSize: 14),
    ),
    dividerTheme: const DividerThemeData(color: line, space: 1),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        minimumSize: const Size(0, 54),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
        textStyle: const TextStyle(
          fontFamily: 'PlexArabic',
          fontSize: 17,
          fontWeight: FontWeight.w600,
        ),
      ),
    ),
  );
}
