package br.com.saudeinsumos.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Visibility
import androidx.compose.material.icons.outlined.VisibilityOff
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.unit.dp
import br.com.saudeinsumos.data.*
import br.com.saudeinsumos.network.Api
import br.com.saudeinsumos.network.mensagemParaUsuario
import kotlinx.coroutines.launch

@Composable
fun LoginScreen(api: Api, store: AuthStore, onLoggedIn: () -> Unit) {
    var email by remember { mutableStateOf("") }
    var senha by remember { mutableStateOf("") }
    var senhaVisivel by remember { mutableStateOf(false) }
    var cadastro by remember { mutableStateOf(false) }
    var nome by remember { mutableStateOf("") }
    var busy by remember { mutableStateOf(false) }
    var error by remember { mutableStateOf<String?>(null) }
    val scope = rememberCoroutineScope()

    // safeDrawingPadding: o conteúdo começa abaixo da barra de status e sobe quando o teclado abre
    Column(
        Modifier.fillMaxSize().safeDrawingPadding().padding(24.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        Text("Saúde & Insumos", style = MaterialTheme.typography.headlineMedium)
        if (cadastro) {
            OutlinedTextField(nome, { nome = it }, label = { Text("Nome") }, singleLine = true, modifier = Modifier.fillMaxWidth())
        }
        OutlinedTextField(
            email,
            { email = it },
            label = { Text("E-mail") },
            singleLine = true,
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email),
            modifier = Modifier.fillMaxWidth()
        )
        OutlinedTextField(
            senha,
            { senha = it },
            label = { Text("Senha") },
            singleLine = true,
            // A senha aparece como pontos; o ícone do olho mostra o texto se o usuário quiser conferir
            visualTransformation = if (senhaVisivel) VisualTransformation.None else PasswordVisualTransformation(),
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
            trailingIcon = {
                IconButton(onClick = { senhaVisivel = !senhaVisivel }) {
                    Icon(
                        if (senhaVisivel) Icons.Outlined.VisibilityOff else Icons.Outlined.Visibility,
                        contentDescription = if (senhaVisivel) "Ocultar senha" else "Mostrar senha"
                    )
                }
            },
            modifier = Modifier.fillMaxWidth()
        )
        error?.let { Text(it, color = MaterialTheme.colorScheme.error) }
        Button(
            enabled = !busy,
            onClick = {
                busy = true
                error = null
                scope.launch {
                    try {
                        if (cadastro) api.registrar(RegistroRequest(nome, email, senha))
                        store.save(api.login(LoginRequest(email, senha)))
                        onLoggedIn()
                    } catch (e: Exception) {
                        // Mostra o motivo que a API informou: senha errada, e-mail já cadastrado,
                        // senha fraca, excesso de tentativas. Só fala em conexão se for mesmo conexão.
                        error = e.mensagemParaUsuario(
                            if (cadastro) "Não foi possível criar a conta. Tente novamente."
                            else "Não foi possível entrar. Tente novamente."
                        )
                    } finally {
                        busy = false
                    }
                }
            },
            modifier = Modifier.fillMaxWidth()
        ) {
            if (busy) CircularProgressIndicator() else Text(if (cadastro) "Criar conta" else "Entrar")
        }
        TextButton(onClick = { cadastro = !cadastro; error = null }) {
            Text(if (cadastro) "Já tenho conta" else "Criar conta")
        }
    }
}
