// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.heightIn
import androidx.compose.material3.ButtonColors
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ProvideTextStyle
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Shape
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import app.nectarlink.android.ui.theme.LocalGlassTheme
import androidx.compose.material3.Button as MaterialButton
import androidx.compose.material3.FilledTonalButton as MaterialTonalButton
import androidx.compose.material3.OutlinedButton as MaterialOutlinedButton
import androidx.compose.material3.TextButton as MaterialTextButton

// Material's buttons with the look's shape, taken by their own names: a screen that imports
// these instead of Material's gets them. One that can't be used now is an outline without a
// fill, so it never stands out more than the ones that work.

/** The border of a button that can't be used now; Glass's keeps a quiet fill, its word dimmed. */
@Composable
private fun unavailableBorder(): BorderStroke? =
    if (LocalGlassTheme.current) null else BorderStroke(1.dp, MaterialTheme.colorScheme.outlineVariant)

@Composable
private fun filled(container: Color, content: Color): ButtonColors = ButtonDefaults.buttonColors(
    containerColor = container,
    contentColor = content,
    disabledContainerColor = if (LocalGlassTheme.current) tileColor() else Color.Transparent,
    disabledContentColor = MaterialTheme.colorScheme.onSurface.copy(alpha = UNAVAILABLE_ALPHA),
)

@Composable
fun Button(
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    shape: Shape = buttonShape(),
    colors: ButtonColors = filled(MaterialTheme.colorScheme.primary, MaterialTheme.colorScheme.onPrimary),
    contentPadding: PaddingValues = ButtonDefaults.ContentPadding,
    content: @Composable RowScope.() -> Unit,
) {
    val source = remember { MutableInteractionSource() }
    MaterialButton(
        onClick = onClick,
        modifier = modifier.pressScale(source),
        enabled = enabled,
        shape = shape,
        colors = colors,
        border = if (enabled) null else unavailableBorder(),
        contentPadding = contentPadding,
        interactionSource = source,
        content = content,
    )
}

@Composable
fun FilledTonalButton(
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    shape: Shape = buttonShape(),
    colors: ButtonColors = filled(tileColor(), onTileColor()),
    contentPadding: PaddingValues = ButtonDefaults.ContentPadding,
    content: @Composable RowScope.() -> Unit,
) {
    val source = remember { MutableInteractionSource() }
    MaterialTonalButton(
        onClick = onClick,
        modifier = modifier.pressScale(source),
        enabled = enabled,
        shape = shape,
        colors = colors,
        border = if (enabled) cardBorder() else unavailableBorder(),
        contentPadding = contentPadding,
        interactionSource = source,
        content = content,
    )
}

@Composable
fun OutlinedButton(
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    colors: ButtonColors = ButtonDefaults.outlinedButtonColors(contentColor = MaterialTheme.colorScheme.onSurface),
    border: BorderStroke = BorderStroke(1.dp, MaterialTheme.colorScheme.outline),
    contentPadding: PaddingValues = ButtonDefaults.ContentPadding,
    content: @Composable RowScope.() -> Unit,
) {
    if (LocalGlassTheme.current) {
        FilledTonalButton(
            onClick = onClick,
            modifier = modifier,
            enabled = enabled,
            // What it can't undo keeps its red.
            colors = filled(tileColor(), colors.contentColor),
            contentPadding = contentPadding,
            content = content,
        )
        return
    }
    val source = remember { MutableInteractionSource() }
    MaterialOutlinedButton(
        onClick = onClick,
        modifier = modifier.pressScale(source),
        enabled = enabled,
        shape = buttonShape(),
        colors = colors,
        border = if (enabled) border else unavailableBorder(),
        contentPadding = contentPadding,
        interactionSource = source,
        content = content,
    )
}

@Composable
fun TextButton(
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    colors: ButtonColors = ButtonDefaults.textButtonColors(),
    contentPadding: PaddingValues = ButtonDefaults.TextButtonContentPadding,
    content: @Composable RowScope.() -> Unit,
) {
    val word = LocalDialogWord.current
    if (word != null && LocalGlassTheme.current) {
        DialogButton(word, onClick, modifier, enabled, colors, content)
        return
    }
    MaterialTextButton(
        onClick = onClick,
        modifier = modifier,
        enabled = enabled,
        shape = buttonShape(),
        colors = colors,
        contentPadding = contentPadding,
        content = content,
    )
}

/**
 * One of a Glass question's words: the one that goes on is filled with the accent, and one with a
 * colour of its own (what it does can't be undone) keeps it on a quiet fill.
 */
@Composable
private fun DialogButton(
    word: DialogWord,
    onClick: () -> Unit,
    modifier: Modifier,
    enabled: Boolean,
    colors: ButtonColors,
    content: @Composable RowScope.() -> Unit,
) {
    val scheme = MaterialTheme.colorScheme
    val source = remember { MutableInteractionSource() }
    val own = colors != ButtonDefaults.textButtonColors()
    val (fill, ink) = when {
        own -> scheme.surfaceContainerHigh to colors.contentColor
        word == DialogWord.CONFIRM -> scheme.primary to scheme.onPrimary
        else -> scheme.surfaceContainerHigh to scheme.onSurface
    }
    MaterialButton(
        onClick = onClick,
        modifier = modifier.heightIn(min = 48.dp).pressScale(source),
        enabled = enabled,
        shape = buttonShape(),
        colors = ButtonDefaults.buttonColors(
            containerColor = fill,
            contentColor = ink,
            disabledContainerColor = scheme.surfaceContainerHigh,
            disabledContentColor = scheme.onSurface.copy(alpha = UNAVAILABLE_ALPHA),
        ),
        contentPadding = PaddingValues(horizontal = 12.dp, vertical = 8.dp),
        interactionSource = source,
    ) { ProvideTextStyle(MaterialTheme.typography.titleMedium.copy(textAlign = TextAlign.Center)) { content() } }
}

/** The other answer beside a [Button] on one of Home's cards: Material's outline, or Glass's quiet fill. */
@Composable
fun QuietButton(onClick: () -> Unit, content: @Composable RowScope.() -> Unit) {
    if (LocalGlassTheme.current) {
        FilledTonalButton(onClick = onClick, content = content)
    } else {
        MaterialOutlinedButton(onClick = onClick, content = content)
    }
}
