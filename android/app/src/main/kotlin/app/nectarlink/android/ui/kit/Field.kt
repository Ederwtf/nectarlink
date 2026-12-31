// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.LocalTextStyle
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextFieldDefaults
import androidx.compose.material3.TextFieldColors
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Shape
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.input.VisualTransformation
import app.nectarlink.android.ui.theme.LocalGlassTheme
import app.nectarlink.android.ui.theme.LocalSolidGlass
import androidx.compose.material3.OutlinedTextField as MaterialOutlinedTextField

/** How much of the ink a Glass field is filled with: seen on the page, a card and a question alike. */
private const val FIELD_FILL = 0.07f

/**
 * A field to type in, taken by Material's own name. Glass's is filled instead of outlined, and has
 * its outline back while it's typed in, when it's wrong, and for who asks for more contrast.
 */
@Composable
fun OutlinedTextField(
    value: String,
    onValueChange: (String) -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    textStyle: TextStyle = LocalTextStyle.current,
    label: (@Composable () -> Unit)? = null,
    placeholder: (@Composable () -> Unit)? = null,
    trailingIcon: (@Composable () -> Unit)? = null,
    supportingText: (@Composable () -> Unit)? = null,
    isError: Boolean = false,
    visualTransformation: VisualTransformation = VisualTransformation.None,
    keyboardOptions: KeyboardOptions = KeyboardOptions.Default,
    keyboardActions: KeyboardActions = KeyboardActions.Default,
    singleLine: Boolean = false,
    maxLines: Int = if (singleLine) 1 else Int.MAX_VALUE,
    minLines: Int = 1,
    shape: Shape? = null,
    colors: TextFieldColors? = null,
) = MaterialOutlinedTextField(
    value = value,
    onValueChange = onValueChange,
    modifier = modifier,
    enabled = enabled,
    textStyle = textStyle,
    label = label,
    placeholder = placeholder,
    trailingIcon = trailingIcon,
    supportingText = supportingText,
    isError = isError,
    visualTransformation = visualTransformation,
    keyboardOptions = keyboardOptions,
    keyboardActions = keyboardActions,
    singleLine = singleLine,
    maxLines = maxLines,
    minLines = minLines,
    shape = shape ?: fieldShape(),
    colors = colors ?: fieldColors(),
)

@Composable
fun fieldShape(): Shape = if (LocalGlassTheme.current) MaterialTheme.shapes.small else OutlinedTextFieldDefaults.shape

@Composable
fun fieldColors(): TextFieldColors = if (LocalGlassTheme.current) glassFieldColors() else OutlinedTextFieldDefaults.colors()

/** A Glass field straight on the page: as white as a card. */
@Composable
fun onPageFieldColors(): TextFieldColors = glassFieldColors(MaterialTheme.colorScheme.surfaceContainer)

@Composable
private fun glassFieldColors(
    fill: Color = MaterialTheme.colorScheme.onSurface.copy(alpha = FIELD_FILL),
): TextFieldColors {
    val scheme = MaterialTheme.colorScheme
    return OutlinedTextFieldDefaults.colors(
        focusedContainerColor = fill,
        unfocusedContainerColor = fill,
        disabledContainerColor = fill,
        errorContainerColor = fill,
        unfocusedBorderColor = if (LocalSolidGlass.current) scheme.outline else Color.Transparent,
        disabledBorderColor = Color.Transparent,
    )
}
