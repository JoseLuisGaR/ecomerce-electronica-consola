using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using MySql.Data.MySqlClient; // Cambiamos la librería a MySQL/MariaDB

class Program
{
    // Cadena de conexión típica para XAMPP/MariaDB local
    private static string connectionString = "Server=localhost;Database=comercio_electronico;Uid=root;Pwd=369123;";
    // NOTA: Si tienes contraseña en root, ponla en Pwd. Si creaste el usuario 'admin', úsalo ahí.

    // Variables de Sesión para Auditoría
    private static int? usuarioIdLogueado = null;
    private static string usuarioNombreLogueado = null;

    static void Main(string[] args)
    {
        Console.Title = "Sistema E-Commerce (MariaDB Edition)";

        // Intentar conectar al iniciar para verificar
        if (Login())
        {
            Console.Clear();
            Console.WriteLine($"Bienvenido al sistema, {usuarioNombreLogueado} (ID: {usuarioIdLogueado}).");
            MostrarMenu();
        }
        else
        {
            Console.WriteLine("Presione cualquier tecla para salir.");
            Console.ReadKey();
        }
    }

    // ==========================================
    // SISTEMA DE LOGIN
    // ==========================================
    static bool Login()
    {
        Console.WriteLine("--- INICIO DE SESIÓN ---");
        Console.Write("Usuario: ");
        string username = Console.ReadLine();

        Console.Write("Contraseña: ");
        string password = Console.ReadLine();

        string hashedPassword = EncriptarSHA256(password);

        using (MySqlConnection connection = new MySqlConnection(connectionString))
        {
            try
            {
                connection.Open();
                // Corregido: Usamos 'password' (según tu diseño) y 'Usuario'
                string query = "SELECT id, nombre FROM Usuario WHERE nombre = @username AND password = @password";

                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    command.Parameters.AddWithValue("@password", hashedPassword);

                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            usuarioIdLogueado = reader.GetInt32("id");
                            usuarioNombreLogueado = reader.GetString("nombre");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine(">> Credenciales incorrectas.");
                            return false;
                        }
                    }
                }
            }
            catch (MySqlException ex)
            {
                Console.WriteLine($"[Error MariaDB] {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Error General] {ex.Message}");
                return false;
            }
        }
    }

    // ==========================================
    // MENÚ PRINCIPAL
    // ==========================================
    static void MostrarMenu()
    {
        int opcion;
        do
        {
            Console.WriteLine("\n=== MENÚ PRINCIPAL ===");
            Console.WriteLine("1. CRUD Usuarios");
            Console.WriteLine("2. CRUD Productos");
            Console.WriteLine("3. Salir");
            Console.Write("Seleccione una opción: ");

            if (!int.TryParse(Console.ReadLine(), out opcion)) continue;

            switch (opcion)
            {
                case 1: CrudUsuarios(); break;
                case 2: CrudProductos(); break;
                case 3: Console.WriteLine("Cerrando sesión..."); break;
                default: Console.WriteLine("Opción no válida."); break;
            }
        } while (opcion != 3);
    }

    // ==========================================
    // CRUD USUARIOS
    // ==========================================
    static void CrudUsuarios()
    {
        int opcion;
        do
        {
            Console.WriteLine("\n--- GESTIÓN DE USUARIOS ---");
            Console.WriteLine("1. Crear Usuario");
            Console.WriteLine("2. Listar Usuarios");
            Console.WriteLine("3. Actualizar Usuario");
            Console.WriteLine("4. Eliminar Usuario");
            Console.WriteLine("5. Volver");
            Console.Write("Opción: ");

            if (!int.TryParse(Console.ReadLine(), out opcion)) continue;

            switch (opcion)
            {
                case 1: CrearUsuario(); break;
                case 2: LeerUsuarios(); break;
                case 3: ActualizarUsuario(); break;
                case 4: EliminarUsuario(); break;
            }
        } while (opcion != 5);
    }

    static void CrearUsuario()
    {
        Console.Write("Nombre: ");
        string nombre = Console.ReadLine();
        Console.Write("Email: ");
        string email = Console.ReadLine();
        Console.Write("Contraseña: ");
        string contrasena = Console.ReadLine();

        string hashedPassword = EncriptarSHA256(contrasena);

        // CAMBIO IMPORTANTE: NOW() en lugar de GETDATE() para MariaDB
        string query = @"
            INSERT INTO Usuario (nombre, email, password, fecha_registro, usuario_creacion_id, fecha_creacion) 
            VALUES (@nombre, @email, @password, NOW(), @usuarioAuditoria, NOW())";

        EjecutarComando(query, cmd =>
        {
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@email", email);
            cmd.Parameters.AddWithValue("@password", hashedPassword);
            cmd.Parameters.AddWithValue("@usuarioAuditoria", (object)usuarioIdLogueado ?? DBNull.Value);
        });
    }

    static void LeerUsuarios()
    {
        using (MySqlConnection conn = new MySqlConnection(connectionString))
        {
            try
            {
                conn.Open();
                // MODIFICACIÓN AQUÍ: Agregamos el WHERE para filtrar
                // Esto dice: "Trae todo, EXCEPTO donde status sea 0"
                string query = "SELECT id, nombre, email, fecha_registro FROM Usuario WHERE status != 0";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    Console.WriteLine("\n--- LISTADO DE USUARIOS (ACTIVOS) ---");
                    Console.WriteLine("{0,-5} {1,-20} {2,-30} {3,-20}", "ID", "NOMBRE", "EMAIL", "FECHA");
                    while (reader.Read())
                    {
                        Console.WriteLine("{0,-5} {1,-20} {2,-30} {3,-20}",
                            reader["id"], reader["nombre"], reader["email"], reader["fecha_registro"]);
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine("Error: " + ex.Message); }
        }
    }

    static void ActualizarUsuario()
    {
        Console.Write("ID del usuario: ");
        if (!int.TryParse(Console.ReadLine(), out int id)) return;

        Console.Write("Nuevo Nombre: ");
        string nombre = Console.ReadLine();
        Console.Write("Nuevo Email: ");
        string email = Console.ReadLine();

        // CAMBIO IMPORTANTE: NOW() para fecha_modificacion
        string query = @"
            UPDATE Usuario 
            SET nombre = @nombre, 
                email = @email,
                usuario_modificacion_id = @usuarioAuditoria,
                fecha_modificacion = NOW()
            WHERE id = @id";

        EjecutarComando(query, cmd =>
        {
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@email", email);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@usuarioAuditoria", (object)usuarioIdLogueado ?? DBNull.Value);
        });
    }

    static void EliminarUsuario()
    {
        Console.Write("ID a eliminar: ");
        if (!int.TryParse(Console.ReadLine(), out int id)) return;

        EjecutarComando("UPDATE Usuario SET status = 0,fecha_modificacion = NOW(), usuario_modificacion_id = @modificado_por WHERE id = @id", cmd => {
            cmd.Parameters.AddWithValue("@id", id);
            // Tienes que agregar esta línea con la variable que tiene el ID del usuario actual
            cmd.Parameters.AddWithValue("@modificado_por", (object)usuarioIdLogueado ?? DBNull.Value);
        });
    }

    // ==========================================
    // CRUD PRODUCTOS
    // ==========================================
    static void CrudProductos()
    {
        int opcion;
        do
        {
            Console.WriteLine("\n--- GESTIÓN DE PRODUCTOS ---");
            Console.WriteLine("1. Crear Producto");
            Console.WriteLine("2. Listar Productos");
            Console.WriteLine("3. Actualizar Producto");
            Console.WriteLine("4. Eliminar Producto");
            Console.WriteLine("5. Volver");
            Console.Write("Opción: ");

            if (!int.TryParse(Console.ReadLine(), out opcion)) continue;

            switch (opcion)
            {
                case 1: CrearProducto(); break;
                case 2: LeerProductos(); break;
                case 3: ActualizarProducto(); break;
                case 4: EliminarProducto(); break;
            }
        } while (opcion != 5);
    }

    static void CrearProducto()
    {
        Console.Write("Nombre: ");
        string nombre = Console.ReadLine();
        Console.Write("Descripción: ");
        string descripcion = Console.ReadLine();
        Console.Write("Precio: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal precio)) return;

        Console.Write("ID Marca: ");
        if (!int.TryParse(Console.ReadLine(), out int marcaId)) return;
        Console.Write("ID Categoría: ");
        if (!int.TryParse(Console.ReadLine(), out int categoriaId)) return;

        // CAMBIO: NOW()
        string query = @"
            INSERT INTO Producto (nombre, descripcion, precio, marca_id, categoria_id, usuario_creacion_id, fecha_creacion) 
            VALUES (@nombre, @descripcion, @precio, @marcaId, @categoriaId, @usuarioAuditoria, NOW())";

        EjecutarComando(query, cmd =>
        {
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@descripcion", descripcion);
            cmd.Parameters.AddWithValue("@precio", precio);
            cmd.Parameters.AddWithValue("@marcaId", marcaId);
            cmd.Parameters.AddWithValue("@categoriaId", categoriaId);
            cmd.Parameters.AddWithValue("@usuarioAuditoria", (object)usuarioIdLogueado ?? DBNull.Value);
        });
    }

    static void LeerProductos()
    {
        using (MySqlConnection conn = new MySqlConnection(connectionString))
        {
            try
            {
                conn.Open();
                string query = @"
                 SELECT p.id, p.nombre, p.precio, m.nombre as Marca 
                 FROM Producto p
                 LEFT JOIN Marca m ON p.marca_id = m.id 
                 WHERE p.status != 0"
                ;

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    Console.WriteLine("\n--- LISTADO DE PRODUCTOS ---");
                    Console.WriteLine("{0,-5} {1,-20} {2,-10} {3,-15}", "ID", "NOMBRE", "PRECIO", "MARCA");
                    while (reader.Read())
                    {
                        string marca = reader["Marca"] != DBNull.Value ? reader["Marca"].ToString() : "N/A";
                        Console.WriteLine("{0,-5} {1,-20} {2,-10} {3,-15}",
                            reader["id"], reader["nombre"], reader["precio"], marca);
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine("Error: " + ex.Message); }
        }
    }

    static void ActualizarProducto()
    {
        Console.Write("ID Producto: ");
        if (!int.TryParse(Console.ReadLine(), out int id)) return;

        Console.Write("Nuevo Nombre: ");
        string nombre = Console.ReadLine();
        Console.Write("Nueva Descripción: ");
        string descripcion = Console.ReadLine();
        Console.Write("Nuevo Precio: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal precio)) return;

        string query = @"
            UPDATE Producto 
            SET nombre = @nombre, descripcion = @descripcion, precio = @precio, 
                usuario_modificacion_id = @usuarioAuditoria, fecha_modificacion = NOW()
            WHERE id = @id";

        EjecutarComando(query, cmd =>
        {
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@descripcion", descripcion);
            cmd.Parameters.AddWithValue("@precio", precio);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@usuarioAuditoria", (object)usuarioIdLogueado ?? DBNull.Value);
        });
    }

    static void EliminarProducto()
    {
        Console.Write("ID a eliminar: ");
        if (!int.TryParse(Console.ReadLine(), out int id)) return;

        EjecutarComando("UPDATE Producto SET status = 0,fecha_modificacion = NOW(), usuario_modificacion_id = @modificado_por WHERE id = @id", cmd => {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@modificado_por", (object)usuarioIdLogueado ?? DBNull.Value);
        });
    }

    // ==========================================
    // UTILIDADES
    // ==========================================
    static void EjecutarComando(string query, Action<MySqlCommand> configurarComando)
    {
        using (MySqlConnection connection = new MySqlConnection(connectionString))
        {
            try
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    configurarComando(command);
                    int filas = command.ExecuteNonQuery();
                    Console.WriteLine(filas > 0 ? ">> Éxito." : ">> No se afectaron registros.");
                }
            }
            catch (MySqlException ex)
            {
                // Código 1452 es error de llave foránea en MySQL
                if (ex.Number == 1452) Console.WriteLine("[Error] El ID de Marca o Categoría no existe.");
                else Console.WriteLine($"[Error SQL] {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Error] {ex.Message}");
            }
        }
    }

    static string EncriptarSHA256(string input)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            StringBuilder builder = new StringBuilder();
            foreach (byte b in bytes) builder.Append(b.ToString("x2"));
            return builder.ToString();
        }
    }
}