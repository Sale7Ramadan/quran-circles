plugins {
    id("com.android.application")
    // The Flutter Gradle Plugin must be applied after the Android and Kotlin Gradle plugins.
    id("dev.flutter.flutter-gradle-plugin")
}

android {
    namespace = "org.qurancircles.quran_circles"
    compileSdk = flutter.compileSdkVersion
    ndkVersion = flutter.ndkVersion

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    defaultConfig {
        applicationId = "org.qurancircles.quran_circles"
        // You can update the following values to match your application needs.
        // For more information, see: https://flutter.dev/to/review-gradle-config.
        minSdk = maxOf(24, flutter.minSdkVersion)
        targetSdk = flutter.targetSdkVersion
        versionCode = flutter.versionCode
        versionName = flutter.versionName
    }

    // Only the opt-in phone build needs the public development certificate for native audio.
    if (providers.gradleProperty("localPhone").orNull == "true") {
        sourceSets.getByName("debug") {
            manifest.srcFile("src/localPhone/AndroidManifest.xml")
            res.srcDir("src/localPhone/res")
            res.srcDir(rootProject.layout.buildDirectory.dir("phone-res").get().asFile)
        }
    }

    // Production signing is configured at deployment.
}

kotlin {
    compilerOptions {
        jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
    }
}

flutter {
    source = "../.."
}
