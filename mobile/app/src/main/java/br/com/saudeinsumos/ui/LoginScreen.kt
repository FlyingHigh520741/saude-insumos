package br.com.saudeinsumos.ui

import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import br.com.saudeinsumos.data.*
import br.com.saudeinsumos.network.Api
import kotlinx.coroutines.launch

@Composable
fun LoginScreen(api: Api, store: AuthStore, onLoggedIn: () -> Unit) {
    var email by remember { mutableStateOf("") }
    var senha by remember { mutableStateOf("") }
    var cadastro by remember { mutableStateOf(false) }
    var nome by remember { mutableStateOf("") }
    var busy by remember { mutableStateOf(false) }
    var error by remember { mutableStateOf<String?>(null) }
    val scope = rememberCoroutineScope()

    Column(Modifier.fillMaxSize().padding(24.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
        Text("Saúde & Insumos", style = MaterialTheme.typography.headlineMedium)
        if (cadastro) OutlinedTextField(nome, { nome = it }, label = { Text("Nome") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(email, { email = it }, label = { Text("E-mail") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(senha, { senha = it }, label = { Text("Senha") }, modifier = Modifier.fillMaxWidth())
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
                    } catch (_: Exception) {
                        error = "Não foi possível conectar. Confira os dados e tente novamente."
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
