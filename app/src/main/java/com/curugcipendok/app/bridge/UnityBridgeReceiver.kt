package com.curugcipendok.app.bridge

import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow

/**
 * Penerima event statis yang dipanggil oleh C# CurugNativeBridge melalui AndroidJavaClass JNI.
 */
object UnityBridgeReceiver {
    private val _isUnityReady = MutableStateFlow(false)
    val isUnityReady: StateFlow<Boolean> = _isUnityReady.asStateFlow()

    private val _stateSnapshot = MutableStateFlow(NativeStateSnapshot())
    val stateSnapshot: StateFlow<NativeStateSnapshot> = _stateSnapshot.asStateFlow()

    private val _captureEvents = MutableSharedFlow<NativeCaptureResult>(extraBufferCapacity = 4)
    val captureEvents: SharedFlow<NativeCaptureResult> = _captureEvents.asSharedFlow()

    @JvmStatic
    fun onUnityEvent(eventType: String, jsonPayload: String) {
        when (eventType.trim().lowercase()) {
            "ready" -> {
                _isUnityReady.value = true
                _stateSnapshot.value = UnityJsonParser.parseStateSnapshot(
                    jsonPayload,
                    _stateSnapshot.value
                )
            }
            "state" -> {
                _stateSnapshot.value = UnityJsonParser.parseStateSnapshot(
                    jsonPayload,
                    _stateSnapshot.value
                )
            }
            "capture" -> {
                val result = UnityJsonParser.parseCaptureResult(jsonPayload)
                _captureEvents.tryEmit(result)
            }
        }
    }

    fun resetForTesting() {
        _isUnityReady.value = false
        _stateSnapshot.value = NativeStateSnapshot()
    }
}
