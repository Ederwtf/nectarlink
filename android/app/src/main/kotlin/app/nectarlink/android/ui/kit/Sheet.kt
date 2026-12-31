// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material3.BottomSheetDefaults
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.SheetState
import androidx.compose.material3.rememberModalBottomSheetState
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.RoundRect
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Outline
import androidx.compose.ui.graphics.Shape
import androidx.compose.ui.unit.Density
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import app.nectarlink.android.ui.theme.LocalGlassTheme
import app.nectarlink.android.ui.theme.glassModalContainerColor
import app.nectarlink.android.ui.theme.glassModalScrimColor

/** How far a Glass sheet stays from the screen's sides and bottom. */
val SHEET_INSET = 8.dp

/** A sheet's corners: a screen's are about 42, so 8 dp inside it they run alongside. */
private val SHEET_CORNER = 34.dp

/** A rectangle [inset] from the sides and the bottom of where it's drawn, all its corners round. */
private class InsetShape(private val inset: Dp, private val corner: Dp) : Shape {
    override fun createOutline(size: Size, layoutDirection: LayoutDirection, density: Density): Outline {
        val room = with(density) { inset.toPx() }
        val radius = with(density) { corner.toPx() }
        return Outline.Rounded(
            RoundRect(
                left = room,
                top = 0f,
                right = (size.width - room).coerceAtLeast(room),
                bottom = (size.height - room).coerceAtLeast(0f),
                cornerRadius = CornerRadius(radius),
            ),
        )
    }
}

private val sheetShape = InsetShape(SHEET_INSET, SHEET_CORNER)

/**
 * A sheet from the bottom, in the look's colours. Glass's floats a little inside the screen's edges,
 * its corners running alongside the screen's; the others' stand on its bottom.
 */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun NectarSheet(
    onDismissRequest: () -> Unit,
    sheetState: SheetState,
    content: @Composable ColumnScope.() -> Unit,
) {
    val glass = LocalGlassTheme.current
    ModalBottomSheet(
        onDismissRequest = onDismissRequest,
        sheetState = sheetState,
        shape = if (glass) sheetShape else BottomSheetDefaults.ExpandedShape,
        containerColor = glassModalContainerColor(),
        contentColor = MaterialTheme.colorScheme.onSurface,
        scrimColor = glassModalScrimColor(),
        dragHandle = { if (glass) Grabber() else BottomSheetDefaults.DragHandle() },
    ) {
        if (glass) {
            Column(Modifier.padding(start = SHEET_INSET, end = SHEET_INSET, bottom = SHEET_INSET), content = content)
        } else {
            content()
        }
    }
}

/** The same, opening to its full height at once. */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun NectarSheet(onDismissRequest: () -> Unit, content: @Composable ColumnScope.() -> Unit) =
    NectarSheet(onDismissRequest, rememberModalBottomSheetState(skipPartiallyExpanded = true), content)

/** The short bar that says a sheet can be dragged. */
@Composable
private fun Grabber() {
    val color = MaterialTheme.colorScheme.outline
    Box(Modifier.padding(top = 6.dp, bottom = 14.dp).size(width = 36.dp, height = 5.dp).drawBehind {
        drawRoundRect(color.copy(alpha = 0.6f), cornerRadius = CornerRadius(size.height / 2))
    })
}
