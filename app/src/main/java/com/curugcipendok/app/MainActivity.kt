package com.curugcipendok.app

import android.Manifest
import android.content.Context
import android.content.pm.PackageManager
import android.net.ConnectivityManager
import android.net.Network
import android.net.NetworkCapabilities
import android.os.Bundle
import android.view.ViewGroup
import android.widget.FrameLayout
import androidx.activity.OnBackPressedCallback
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.ui.platform.ComposeView
import androidx.compose.ui.platform.ViewCompositionStrategy
import androidx.core.content.ContextCompat
import androidx.core.view.ViewCompat
import androidx.core.view.WindowCompat
import androidx.lifecycle.lifecycleScope
import androidx.lifecycle.setViewTreeLifecycleOwner
import androidx.lifecycle.setViewTreeViewModelStoreOwner
import androidx.savedstate.setViewTreeSavedStateRegistryOwner
import com.curugcipendok.app.bridge.UnityBridgeController
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.ui.CurugAppRoot
import com.curugcipendok.app.ui.theme.CurugCipendokAppTheme
import com.unity3d.player.UnityPlayerGameActivity

/**
 * Activity utama Hybrid UaaL: me-render Unity ARCore SurfaceView di lapisan bawah
 * dan overlay Jetpack Compose (Biophilic Nature UI) tepat di atasnya.
 */
class MainActivity : UnityPlayerGameActivity() {

    private val stateController by lazy {
        CurugStateController(
            gateway = UnityBridgeController,
            onRequestCameraPermission = ::requestCameraPermission
        )
    }

    private val cameraPermissionLauncher = registerForActivityResult(
        ActivityResultContracts.RequestPermission()
    ) { granted ->
        stateController.onCameraPermissionResult(granted)
    }

    private val connectivityManager by lazy {
        getSystemService(Context.CONNECTIVITY_SERVICE) as? ConnectivityManager
    }

    private var networkCallbackRegistered = false

    private val networkCallback = object : ConnectivityManager.NetworkCallback() {
        override fun onAvailable(network: Network) {
            dispatchNetworkStatus()
        }

        override fun onCapabilitiesChanged(network: Network, capabilities: NetworkCapabilities) {
            dispatchNetworkStatus()
        }

        override fun onLost(network: Network) {
            dispatchNetworkStatus()
        }

        override fun onUnavailable() {
            runOnUiThread {
                stateController.onNetworkAvailabilityChanged(false)
            }
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        WindowCompat.setDecorFitsSystemWindows(window, false)
        stateController.attach(lifecycleScope)

        val hasCamera = hasCameraPermission()
        stateController.onCameraPermissionResult(hasCamera, fromResumeCheck = true)

        val decorView = window.decorView
        decorView.setViewTreeLifecycleOwner(this)
        decorView.setViewTreeViewModelStoreOwner(this)
        decorView.setViewTreeSavedStateRegistryOwner(this)

        val rootContainer = findViewById<FrameLayout>(contentViewId)
        val composeView = ComposeView(this).apply {
            setViewCompositionStrategy(ViewCompositionStrategy.DisposeOnViewTreeLifecycleDestroyed)
            setContent {
                CurugCipendokAppTheme {
                    CurugAppRoot(stateController)
                }
            }
        }
        ViewCompat.setZ(composeView, 100f)
        rootContainer?.addView(
            composeView,
            FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.MATCH_PARENT
            )
        )

        onBackPressedDispatcher.addCallback(
            this,
            object : OnBackPressedCallback(true) {
                override fun handleOnBackPressed() {
                    if (!stateController.goBack()) {
                        moveTaskToBack(true)
                    }
                }
            }
        )

        stateController.requestInitialUnityState()
    }

    override fun onStart() {
        super.onStart()
        registerNetworkMonitor()
    }

    override fun onStop() {
        unregisterNetworkMonitor()
        super.onStop()
    }

    override fun onPause() {
        stateController.onAppBackgrounded()
        super.onPause()
    }

    override fun onResume() {
        super.onResume()
        stateController.onCameraPermissionResult(
            granted = hasCameraPermission(),
            fromResumeCheck = true
        )
        stateController.onAppResumed()
        stateController.onNetworkAvailabilityChanged(isInternetAvailable())
    }

    private fun registerNetworkMonitor() {
        if (networkCallbackRegistered) return
        val cm = connectivityManager ?: return
        try {
            cm.registerDefaultNetworkCallback(networkCallback)
            networkCallbackRegistered = true
        } catch (_: Throwable) {
            // Fallback to explicit poll via isInternetAvailable() on resume
        }
        stateController.onNetworkAvailabilityChanged(isInternetAvailable())
    }

    private fun unregisterNetworkMonitor() {
        if (!networkCallbackRegistered) return
        val cm = connectivityManager ?: return
        try {
            cm.unregisterNetworkCallback(networkCallback)
        } catch (_: Throwable) {
        } finally {
            networkCallbackRegistered = false
        }
    }

    private fun dispatchNetworkStatus() {
        val available = isInternetAvailable()
        runOnUiThread {
            stateController.onNetworkAvailabilityChanged(available)
        }
    }

    private fun isInternetAvailable(): Boolean {
        val cm = connectivityManager ?: return true
        val activeNetwork = cm.activeNetwork ?: return false
        val capabilities = cm.getNetworkCapabilities(activeNetwork) ?: return false
        return capabilities.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET) &&
            capabilities.hasCapability(NetworkCapabilities.NET_CAPABILITY_VALIDATED)
    }

    private fun hasCameraPermission(): Boolean {
        return ContextCompat.checkSelfPermission(
            this,
            Manifest.permission.CAMERA
        ) == PackageManager.PERMISSION_GRANTED
    }

    private fun requestCameraPermission() {
        if (hasCameraPermission()) {
            stateController.onCameraPermissionResult(true)
            return
        }
        try {
            cameraPermissionLauncher.launch(Manifest.permission.CAMERA)
        } catch (_: Throwable) {
            stateController.onCameraPermissionResult(false)
        }
    }
}
