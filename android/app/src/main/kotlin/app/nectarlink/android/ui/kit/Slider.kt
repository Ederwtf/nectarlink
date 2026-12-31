// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SliderColors
import androidx.compose.material3.SliderDefaults
import androidx.compose.material3.SliderState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import app.nectarlink.android.ui.theme.LocalGlassTheme
import androidx.compose.material3.Slider as MaterialSlider

private val KNOB_WIDTH = 38.dp
private val KNOB_HEIGHT = 24.dp
private val TRACK = 6.dp

/** A slider as the look draws it, taken by Material's own name: Glass's is a thin line with a white knob. */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun Slider(
    value: Float,
    onValueChange: (Float) -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    onValueChangeFinished: (() -> Unit)? = null,
    colors: SliderColors? = null,
    steps: Int = 0,
    valueRange: ClosedFloatingPointRange<Float> = 0f..1f,
) {
    if (!LocalGlassTheme.current) {
        MaterialSlider(
            value = value,
            onValueChange = onValueChange,
            modifier = modifier,
            enabled = enabled,
            onValueChangeFinished = onValueChangeFinished,
            colors = colors ?: SliderDefaults.colors(),
            steps = steps,
            valueRange = valueRange,
        )
        return
    }
    val scheme = MaterialTheme.colorScheme
    // A slider on a coloured card brings that card's colours along.
    val done = colors?.activeTrackColor ?: scheme.primary
    val left = colors?.inactiveTrackColor ?: scheme.surfaceContainerHighest
    val state = remember(steps, valueRange) { SliderState(value, steps, valueRange) }
    state.value = value
    MaterialSlider(
        state = state,
        onValueChange = onValueChange,
        modifier = modifier.graphicsLayer { alpha = if (enabled) 1f else UNAVAILABLE_ALPHA },
        enabled = enabled,
        onValueChangeFinished = onValueChangeFinished,
        thumb = { Knob() },
        track = { Track(it, done, left) },
    )
}

@Composable
private fun Knob() {
    Box(
        Modifier
            .size(KNOB_WIDTH, KNOB_HEIGHT)
            .shadow(3.dp, CircleShape)
            .drawBehind {
                val round = CornerRadius(size.height / 2)
                drawRoundRect(Color.White, cornerRadius = round)
                val line = 0.5.dp.toPx()
                drawRoundRect(
                    Color.Black.copy(alpha = 0.12f),
                    Offset(line / 2, line / 2),
                    Size(size.width - line, size.height - line),
                    round,
                    style = Stroke(line),
                )
            },
    )
}

/** The line, from edge to edge of the slider: Material lays it out half a knob in from each. */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun Track(state: SliderState, done: Color, left: Color) {
    Box(
        Modifier.fillMaxWidth().height(TRACK).drawBehind {
            val share = state.coercedValueAsFraction
            val out = KNOB_WIDTH.toPx() / 2
            val round = CornerRadius(size.height / 2)
            drawRoundRect(left, Offset(-out, 0f), Size(size.width + out * 2, size.height), round)
            val width = out + size.width * share
            val x = if (layoutDirection == LayoutDirection.Rtl) size.width + out - width else -out
            drawRoundRect(done, Offset(x, 0f), Size(width, size.height), round)
        },
    )
}
