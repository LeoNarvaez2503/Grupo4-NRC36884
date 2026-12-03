package ec.edu.monster.util;

import java.sql.Connection;
import java.sql.DriverManager;
import java.sql.SQLException;

/**
 * Gestor de conexiones JDBC hacia MySQL en AWS RDS.
 * Puerto: 3306 | Base de datos: eurekabank_db
 */
public class ConexionDB {

    private static final String DEFAULT_URL =
            "jdbc:mysql://database-1.cjq6q8wk86a7.sa-east-1.rds.amazonaws.com:3306/eurekabank_db?sslMode=REQUIRED&fallbackToSystemKeyStore=false&serverTimezone=UTC&characterEncoding=UTF-8";
    private static final String DEFAULT_USER = "admin";
    private static final String DEFAULT_PASS = cargarContrasenaLocal();

    private static String cargarContrasenaLocal() {
        try (var in = ConexionDB.class.getClassLoader().getResourceAsStream("eurekabank-local.properties")) {
            if (in == null) return "";
            var props = new java.util.Properties();
            props.load(in);
            return props.getProperty("password", "");
        } catch (java.io.IOException e) {
            throw new ExceptionInInitializerError("No se pudo leer la configuración local de la base de datos: " + e.getMessage());
        }
    }

    static {
        try {
            Class.forName("com.mysql.cj.jdbc.Driver");
        } catch (ClassNotFoundException e) {
            throw new ExceptionInInitializerError("No se encontró el driver JDBC de MySQL: " + e.getMessage());
        }
    }

    private ConexionDB() {
    }

    public static Connection getConexion() throws SQLException {
        String url = obtenerPropiedad("EUREKABANK_DB_URL", "eurekabank.db.url", DEFAULT_URL);
        String user = obtenerPropiedad("EUREKABANK_DB_USER", "eurekabank.db.user", DEFAULT_USER);
        String pass = obtenerPropiedad("EUREKABANK_DB_PASS", "eurekabank.db.pass", DEFAULT_PASS);
        Connection conn = DriverManager.getConnection(url, user, pass);
        conn.setTransactionIsolation(Connection.TRANSACTION_READ_COMMITTED);
        return conn;
    }

    private static String obtenerPropiedad(String envKey, String sysKey, String valorDefecto) {
        String sys = System.getProperty(sysKey);
        if (sys != null && !sys.isBlank()) {
            return sys.trim();
        }
        String env = System.getenv(envKey);
        if (env != null && !env.isBlank()) {
            return env.trim();
        }
        return valorDefecto;
    }
}
