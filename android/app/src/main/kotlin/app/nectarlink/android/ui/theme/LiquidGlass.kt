// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.theme

import android.graphics.RenderEffect
import android.graphics.RuntimeShader
import android.graphics.Shader
import android.os.Build
import androidx.annotation.RequiresApi
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.Stable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawWithCache
import androidx.compose.ui.draw.drawWithContent
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.RoundRect
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.asComposeRenderEffect
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.drawscope.clipPath
import androidx.compose.ui.graphics.drawscope.translate
import androidx.compose.ui.graphics.layer.GraphicsLayer
import androidx.compose.ui.graphics.layer.drawLayer
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.graphics.rememberGraphicsLayer
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.layout.positionInRoot
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp

/**
 * The content that floating glass controls sit over. The source records what it draws
 * into [layer]; glass surfaces redraw that recording, bent at their edges.
 */
@Stable
class GlassBackdrop internal constructor(internal val layer: GraphicsLayer) {
    internal var origin by mutableStateOf(Offset.Zero)
    internal var recorded by mutableStateOf(false)
}

@Composable
fun rememberGlassBackdrop(): GlassBackdrop {
    val layer = rememberGraphicsLayer()
    return remember(layer) { GlassBackdrop(layer) }
}

/** Marks the content that [liquidGlass] surfaces refract. Drawing is unchanged. */
fun Modifier.glassBackdropSource(backdrop: GlassBackdrop, enabled: Boolean): Modifier =
    if (!enabled || Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU) {
        this
    } else {
        this
            .onGloballyPositioned { backdrop.origin = it.positionInRoot() }
            .drawWithContent {
                backdrop.layer.record { this@drawWithContent.drawContent() }
                drawLayer(backdrop.layer)
                backdrop.recorded = true
            }
    }

/**
 * Glass for a control that floats: what's behind it blurred, bent a little toward the rim like a
 * lens, under a [tint] that keeps text readable over anything (`themes.glass.material`), with a
 * bright edge of one strength all round. It is [solidColor] where the shader isn't available
 * (Android 12 and older) or [enabled] is false.
 */
@Composable
fun Modifier.liquidGlass(
    backdrop: GlassBackdrop?,
    enabled: Boolean,
    cornerRadius: Dp,
    tint: Color,
    solidColor: Color,
    edgeColor: Color,
): Modifier {
    val shaderActive = enabled && backdrop != null && Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU
    val origin = remember { mutableStateOf(Offset.Zero) }
    return this
        .then(if (shaderActive) Modifier.onGloballyPositioned { origin.value = it.positionInRoot() } else Modifier)
        .drawWithCache {
            val r = cornerRadius.toPx().coerceAtMost(size.minDimension / 2f)
            val path = Path().apply { addRoundRect(RoundRect(0f, 0f, size.width, size.height, CornerRadius(r, r))) }
            // Inside the edge, so the line isn't half cut off.
            val line = 1.dp.toPx()
            val inner = (r - line / 2f).coerceAtLeast(0f)
            val rim = Path().apply {
                addRoundRect(RoundRect(line / 2f, line / 2f, size.width - line / 2f, size.height - line / 2f, CornerRadius(inner, inner)))
            }
            val stroke = Stroke(width = line)
            val glassLayer = if (shaderActive) {
                obtainGraphicsLayer().also {
                    it.renderEffect = Lens.effect(
                        width = size.width,
                        height = size.height,
                        radius = r,
                        band = (r * 0.9f).coerceAtLeast(12.dp.toPx()),
                        bend = 9.dp.toPx(),
                        blur = Tokens.GLASS_BLUR_DP.dp.toPx() / 2f,
                    ).asComposeRenderEffect()
                }
            } else {
                null
            }
            onDrawBehind {
                if (glassLayer != null && backdrop != null && backdrop.recorded) {
                    val dx = backdrop.origin.x - origin.value.x
                    val dy = backdrop.origin.y - origin.value.y
                    glassLayer.record {
                        translate(dx, dy) { drawLayer(backdrop.layer) }
                    }
                    clipPath(path) { drawLayer(glassLayer) }
                    drawPath(path, tint)
                } else {
                    drawPath(path, solidColor)
                }
                drawPath(rim, edgeColor, style = stroke)
            }
        }
}

/**
 * A pane of the app's glass with [corner] corners, over what [backdrop] records: the tab bar, a
 * page's bar buttons. Solid where the phone or its owner asks for that ([LocalSolidGlass]), with a
 * line that's seen.
 */
@Composable
fun Modifier.glassPane(backdrop: GlassBackdrop?, corner: Dp): Modifier {
    val scheme = MaterialTheme.colorScheme
    val dark = scheme.surface.luminance() < 0.5f
    val solid = LocalSolidGlass.current
    val pane = scheme.surfaceContainer
    return liquidGlass(
        backdrop = backdrop,
        enabled = !solid,
        cornerRadius = corner,
        tint = pane.copy(alpha = if (dark) Tokens.GLASS_BAR_DARK else Tokens.GLASS_BAR_LIGHT),
        solidColor = pane,
        edgeColor = when {
            solid -> scheme.outline
            dark -> Color.White.copy(alpha = Tokens.GLASS_EDGE_DARK)
            else -> Color.Black.copy(alpha = Tokens.GLASS_LINE_LIGHT)
        },
    )
}

@RequiresApi(Build.VERSION_CODES.TIRAMISU)
private object Lens {
    // Signed distance to the rounded rectangle gives each pixel its distance from the rim
    // and the rim's outward normal. Inside a band along the rim the backdrop is sampled
    // further in, so it appears magnified and bent the way thick glass bends light. No light is
    // painted on: what's behind it is all there is to see.
    private const val AGSL = """
        uniform shader content;
        uniform float2 size;
        uniform float radius;
        uniform float band;
        uniform float bend;

        half4 main(float2 p) {
            float2 c = size * 0.5;
            float2 q = abs(p - c) - (c - radius);
            float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            float edge = clamp(1.0 + d / band, 0.0, 1.0);
            float2 outward = sign(p - c) * max(q, 0.0);
            float len = length(outward);
            float2 n = len > 0.0001 ? outward / len : float2(0.0, 0.0);
            float shape = edge * edge * edge;
            return content.eval(p - n * shape * bend);
        }
    """

    fun effect(width: Float, height: Float, radius: Float, band: Float, bend: Float, blur: Float): RenderEffect {
        val shader = RuntimeShader(AGSL).apply {
            setFloatUniform("size", width, height)
            setFloatUniform("radius", radius)
            setFloatUniform("band", band)
            setFloatUniform("bend", bend)
        }
        val lens = RenderEffect.createRuntimeShaderEffect(shader, "content")
        val blurred = RenderEffect.createBlurEffect(blur, blur, Shader.TileMode.CLAMP)
        return RenderEffect.createChainEffect(lens, blurred)
    }
}
