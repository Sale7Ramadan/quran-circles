package org.qurancircles.quran_circles

import android.Manifest
import android.content.Context
import android.content.pm.PackageManager
import android.location.LocationManager
import android.os.CancellationSignal
import android.os.Handler
import android.os.Looper
import androidx.core.content.ContextCompat
import androidx.core.location.LocationManagerCompat
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.MethodChannel

class MainActivity : FlutterActivity() {
    private val preferences by lazy { getSharedPreferences("prayer_preferences", Context.MODE_PRIVATE) }
    private val ui = Handler(Looper.getMainLooper())
    private var locationResult: MethodChannel.Result? = null
    private var locationRequest: CancellationSignal? = null
    private val timeout = Runnable { finishLocation(null) }

    override fun configureFlutterEngine(engine: FlutterEngine) {
        super.configureFlutterEngine(engine)
        MethodChannel(engine.dartExecutor.binaryMessenger, "quran_circles/prayer_location")
            .setMethodCallHandler { call, result ->
                when (call.method) {
                    "selected" -> result.success(preferences.getString("governorate", null))
                    "select" -> {
                        val code = call.argument<String>("governorate")
                        preferences.edit().putString("governorate", code).apply()
                        result.success(null)
                    }
                    "locate" -> locate(call.argument<Boolean>("retry") == true, result)
                    else -> result.notImplemented()
                }
            }
    }

    private fun locate(retry: Boolean, result: MethodChannel.Result) {
        if (locationResult != null) {
            result.success(null)
            return
        }
        locationResult = result
        if (checkSelfPermission(Manifest.permission.ACCESS_COARSE_LOCATION) == PackageManager.PERMISSION_GRANTED) {
            readLocation()
        } else if (retry || !preferences.getBoolean("asked", false)) {
            preferences.edit().putBoolean("asked", true).apply()
            requestPermissions(arrayOf(Manifest.permission.ACCESS_COARSE_LOCATION), LOCATION_PERMISSION)
        } else {
            finishLocation(null)
        }
    }

    private fun readLocation() {
        val manager = getSystemService(LocationManager::class.java) ?: run {
            finishLocation(null)
            return
        }
        val available = manager.getProviders(true)
        val provider = listOf("fused", LocationManager.NETWORK_PROVIDER, LocationManager.GPS_PROVIDER)
            .firstOrNull { it in available }
        if (provider == null) {
            finishLocation(null)
            return
        }

        val request = CancellationSignal()
        locationRequest = request
        ui.postDelayed(timeout, 5000)
        try {
            LocationManagerCompat.getCurrentLocation(manager, provider, request, ContextCompat.getMainExecutor(this)) {
                location ->
                if (locationRequest == request) {
                    finishLocation(location?.let { mapOf("latitude" to it.latitude, "longitude" to it.longitude) })
                }
            }
        } catch (_: SecurityException) {
            finishLocation(null)
        } catch (_: IllegalArgumentException) {
            finishLocation(null)
        }
    }

    private fun finishLocation(value: Map<String, Double>?) {
        ui.removeCallbacks(timeout)
        val request = locationRequest
        locationRequest = null
        val result = locationResult
        locationResult = null
        request?.cancel()
        result?.success(value)
    }

    override fun onRequestPermissionsResult(request: Int, permissions: Array<String>, grants: IntArray) {
        super.onRequestPermissionsResult(request, permissions, grants)
        if (request != LOCATION_PERMISSION || locationResult == null) return
        if (grants.firstOrNull() == PackageManager.PERMISSION_GRANTED) readLocation() else finishLocation(null)
    }

    override fun onDestroy() {
        finishLocation(null)
        super.onDestroy()
    }

    companion object {
        private const val LOCATION_PERMISSION = 3401
    }
}
