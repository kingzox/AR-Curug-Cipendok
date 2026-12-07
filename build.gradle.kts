// Top-level build file where you can add configuration options common to all sub-projects/modules.
plugins {
    idea
    alias(libs.plugins.android.application) apply false
    alias(libs.plugins.android.library) apply false
    alias(libs.plugins.kotlin.compose) apply false
}

idea {
    module {
        excludeDirs.addAll(files(
            "CurugCipendok",
            "Backup_CurugCipendok_PreSetup",
            "curug cipendok",
            "UnityExport/unityLibrary/build"
        ))
    }
}
