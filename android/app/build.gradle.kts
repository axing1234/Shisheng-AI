plugins {
 id("com.android.application") version "8.10.1"
 id("org.jetbrains.kotlin.android") version "2.1.21"
 id("org.jetbrains.kotlin.plugin.compose") version "2.1.21"
}
android {
 namespace="top.axing.shisheng"
 compileSdk=35
 defaultConfig {
  applicationId="top.axing.shisheng"
  minSdk=26
  targetSdk=35
  versionCode=10000
  versionName="1.0.0"
  ndk { abiFilters.add("arm64-v8a") }
 }
 buildFeatures { compose=true; buildConfig=true }
 compileOptions { sourceCompatibility=JavaVersion.VERSION_17;targetCompatibility=JavaVersion.VERSION_17 }
 packaging { jniLibs.useLegacyPackaging=true;resources.excludes.addAll(listOf("META-INF/DEPENDENCIES","META-INF/LICENSE*","META-INF/NOTICE*")) }
}
dependencies {
 implementation(platform("androidx.compose:compose-bom:2025.05.01"))
 implementation("androidx.activity:activity-compose:1.10.1")
 implementation("androidx.compose.material3:material3")
 implementation("androidx.compose.material:material-icons-core")
 implementation("androidx.core:core-ktx:1.16.0")
 implementation("org.jetbrains.kotlinx:kotlinx-coroutines-android:1.10.2")
 implementation("io.github.junkfood02.youtubedl-android:library:0.18.1")
 implementation("io.github.junkfood02.youtubedl-android:ffmpeg:0.18.1")
}
