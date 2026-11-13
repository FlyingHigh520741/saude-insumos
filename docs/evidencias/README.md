# Evidências de testes

Prints dos testes manuais executados pelo Swagger (`http://localhost:5035/swagger`), com o banco recém-criado pelo `schema.sql` + `seed.sql`. Servem de evidência para o plano de testes (parte 3 da entrega).

| # | Endpoint | Cenário | Esperado | Obtido | Evidência |
|---|---|---|---|---|---|
| 01 | `POST /api/unidades` | Criar unidade com dados válidos | 201 Created, unidade com id novo | 201, id 5 | [01-post-unidade-201.png](01-post-unidade-201.png) |
| 02 | `PUT /api/unidades/5` | Editar o nome da unidade criada | 200 OK, unidade com o nome novo | 200, nome "UBS Parque das Árvores EDITADA" | [02-put-unidade-200.png](02-put-unidade-200.png) |
| 03 | `DELETE /api/unidades/5` | Apagar a unidade criada | 204 No Content; depois disso, `GET /api/unidades/5` devolve 404 | 204 | [03-delete-unidade-204.png](03-delete-unidade-204.png) |
| 04 | `POST /api/unidades` | Criar unidade com nome vazio (caso de erro) | 400 Bad Request com a mensagem de validação | 400, "O nome é obrigatório." e "O nome deve ter entre 3 e 120 caracteres." | [04-post-unidade-invalida-400.png](04-post-unidade-invalida-400.png) |
