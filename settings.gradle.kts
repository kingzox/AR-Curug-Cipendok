pluginManagement {
    repositories {
        google {
            content {
                includeGroupByRegex("com\\.android.*")
                includeGroupByRegex("com\\.google.*")
                includeGroupByRegex("androidx.*")
            }
        }
        mavenCentral()
        gradlePluginPortal()
    }
}
plugins {
    id("org.gradle.toolchains.foojay-resolver-convention") version "1.0.0"
}
dependencyResolutionManagement {
    repositoriesMode.set(RepositoriesMode.PREFER_SETTINGS)
    repositories {
        google()
        mavenCentral()
        flatDir {
            dirs(file("UnityExport/unityLibrary/libs"))
        }
    }
}

rootProject.name = "CurugCipendokApp"
include(":app")
include(":unityLibrary")
project(":unityLibrary").projectDir = file("UnityExport/unityLibrary")
include(":unityLibrary:xrmanifest.androidlib")
project(":unityLibrary:xrmanifest.androidlib").projectDir = file("UnityExport/unityLibrary/xrmanifest.androidlib")
