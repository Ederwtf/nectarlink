// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui

import android.app.Application
import android.content.Context
import android.content.ContextWrapper
import android.graphics.Bitmap
import android.graphics.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.material3.LocalContentColor
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SnackbarHostState
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.asAndroidBitmap
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.ViewRootForTest
import androidx.compose.ui.test.captureToImage
import androidx.compose.ui.test.hasScrollAction
import androidx.compose.ui.test.isRoot
import androidx.compose.ui.test.junit4.v2.createComposeRule
import androidx.compose.ui.test.performTouchInput
import androidx.compose.ui.test.swipeUp
import app.nectarlink.android.NectarlinkApplication
import app.nectarlink.android.R
import app.nectarlink.android.elevated.Elevated
import app.nectarlink.android.ui.kit.ConfirmDialog
import app.nectarlink.android.ui.remote.ControlPcScene
import app.nectarlink.android.ui.settings.ChoiceSheet
import app.nectarlink.android.ui.theme.Appearance
import app.nectarlink.android.ui.theme.LocalReducedMotion
import app.nectarlink.android.ui.theme.NectarlinkTheme
import app.nectarlink.android.ui.theme.wantsSolidGlass
import org.junit.After
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.annotation.Config
import org.robolectric.annotation.ConscryptMode
import org.robolectric.annotation.GraphicsMode
import java.io.File

/**
 * Home and Settings under the dock, a sheet and a question over them, in Glass and Bloom. With
 * NECTARLINK_PICTURES set to a folder it saves each as a picture, to hold two versions against each other.
 */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35], application = Application::class, qualifiers = "w393dp-h873dp-xhdpi")
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@ConscryptMode(ConscryptMode.Mode.OFF)
class MainPicturesTest {
    @get:Rule val compose = createComposeRule()

    private val app = RuntimeEnvironment.getApplication()
    private val scene by lazy { ControlPcScene(app) }
    private val folder = System.getenv("NECTARLINK_PICTURES")?.let(::File)
    private lateinit var nav: AppNav

    private enum class Over { Nothing, Question, Sheet }

    private var over by mutableStateOf(Over.Nothing)
    private var look by mutableStateOf(Appearance(theme = "glass", mode = "light", dynamicColor = false))

    private val looks = listOf(
        "glass-light" to Appearance(theme = "glass", mode = "light", dynamicColor = false),
        "glass-dark" to Appearance(theme = "glass", mode = "dark", dynamicColor = false),
        "glass-black" to Appearance(theme = "glass", mode = "dark", seed = "black", amoled = true, dynamicColor = false),
        "bloom-light" to Appearance(theme = "bloom", mode = "light", dynamicColor = false),
        "bloom-dark" to Appearance(theme = "bloom", mode = "dark", dynamicColor = false),
    )

    /** The app's own Application for the screens that ask it for the updater, without starting anything. */
    private val nectarlink = NectarlinkApplication().also {
        ContextWrapper::class.java.getDeclaredMethod("attachBaseContext", Context::class.java)
            .apply { isAccessible = true }.invoke(it, app)
    }

    init {
        // Settings asks it whether it's set up.
        Elevated::class.java.getDeclaredField("context").apply { isAccessible = true }.set(null, app)
        // Software drawing has no shaders, which the glass is made of.
        System.setProperty("robolectric.pixelCopyRenderMode", "hardware")
    }

    @After
    fun softwareAgain() {
        System.clearProperty("robolectric.pixelCopyRenderMode")
    }

    private fun start() {
        scene.paired(ControlPcScene.pc())
        val preferences = Preferences(app)
        compose.setContent {
            nav = rememberAppNav()
            val snackbar = remember { SnackbarHostState() }
            val scope = rememberCoroutineScope()
            val here = LocalContext.current
            val context = remember(here) {
                object : ContextWrapper(here) {
                    override fun getApplicationContext(): Context = nectarlink
                }
            }
            NectarlinkTheme(look) {
                CompositionLocalProvider(
                    LocalContext provides context,
                    LocalReducedMotion provides true,
                    LocalContentColor provides MaterialTheme.colorScheme.onSurface,
                ) {
                    Box(Modifier.fillMaxSize().background(MaterialTheme.colorScheme.background)) {
                        MainRoute(
                            core = scene.core,
                            state = scene.core.state.value,
                            nav = nav,
                            appearance = look,
                            preferences = preferences,
                            snackbar = snackbar,
                            showWhatsNewGuideBanner = false,
                            crash = remember { CrashCardState(scope) },
                            starAskedNow = false,
                            onQuitApp = {},
                        )
                        when (over) {
                            Over.Nothing -> Unit
                            Over.Question -> ConfirmDialog(
                                title = app.getString(R.string.unpair_title, "Studio PC"),
                                text = app.getString(R.string.unpair_text),
                                confirm = app.getString(R.string.action_unpair),
                                destructive = true,
                                onConfirm = {},
                                onDismiss = {},
                            )
                            Over.Sheet -> ChoiceSheet(
                                title = app.getString(R.string.settings_mode),
                                options = listOf("system", "light", "dark").zip(
                                    listOf(R.string.mode_system, R.string.mode_light, R.string.mode_dark).map(app::getString),
                                ),
                                selected = "light",
                                onSelect = {},
                                onDismiss = {},
                            )
                        }
                    }
                }
            }
        }
    }

    /** Saves the screen in every look, with whatever window is over it. */
    private fun take(name: String) {
        for ((lookName, appearance) in looks) {
            compose.runOnUiThread { look = appearance }
            compose.waitForIdle()
            // The page, and the window over it if there's one: drawn as the phone does it, shaders too.
            val windows = compose.onAllNodes(isRoot()).fetchSemanticsNodes().map { (it.root as ViewRootForTest).view }
            val picture = compose.onAllNodes(isRoot())[0].captureToImage().asAndroidBitmap().copy(Bitmap.Config.ARGB_8888, true)
            if (windows.size > 1) {
                compose.runOnUiThread {
                    val top = windows.last()
                    val canvas = Canvas(picture)
                    // A question's window is as large as the question, and the system dims what's under it.
                    if (top.height < picture.height * 9 / 10) canvas.drawColor(android.graphics.Color.argb(82, 0, 0, 0))
                    canvas.translate((picture.width - top.width) / 2f, (picture.height - top.height) / 2f)
                    top.draw(canvas)
                }
            }
            // Something is drawn: not one colour.
            assertTrue(name, (0 until picture.height step 7).map { picture.getPixel(picture.width / 3, it) }.toSet().size > 1)
            if (folder != null) {
                folder.mkdirs()
                File(folder, "main-$name-$lookName.png").outputStream().use { picture.compress(Bitmap.CompressFormat.PNG, 100, it) }
            }
        }
    }

    @Test
    fun `home and settings in every look`() {
        start()
        take("home")
        compose.runOnUiThread { nav.tab = Tab.Settings }
        compose.waitForIdle()
        take("settings")
    }

    @Test
    fun `the page scrolled on under the dock, and solid glass when asked for`() {
        start()
        compose.onAllNodes(hasScrollAction())[0].performTouchInput { swipeUp(startY = bottom * 0.7f, endY = bottom * 0.45f) }
        compose.waitForIdle()
        take("scrolled")
        android.provider.Settings.Secure.putInt(app.contentResolver, "high_text_contrast_enabled", 1)
        assertTrue(wantsSolidGlass(app))
    }

    @Test
    fun `a question and a sheet over the page`() {
        start()
        compose.runOnUiThread { over = Over.Question }
        compose.waitForIdle()
        take("question")
        compose.runOnUiThread { over = Over.Sheet }
        compose.waitForIdle()
        take("sheet")
    }

    @Test
    @Config(fontScale = 2f)
    fun `with text twice as large`() {
        start()
        take("home-200")
        compose.runOnUiThread { nav.tab = Tab.Settings }
        compose.waitForIdle()
        take("settings-200")
    }

    @Test
    @Config(qualifiers = "ar-ldrtl-w393dp-h873dp-xhdpi")
    fun `from right to left`() {
        start()
        take("home-ar")
    }
}
