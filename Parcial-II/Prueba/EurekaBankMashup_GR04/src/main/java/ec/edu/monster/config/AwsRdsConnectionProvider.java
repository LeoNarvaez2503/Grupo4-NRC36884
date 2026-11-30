package ec.edu.monster.config;

import java.util.HashMap;
import java.util.Map;
import org.hibernate.engine.jdbc.connections.internal.DriverManagerConnectionProviderImpl;

/**
 * Proveedor JDBC que garantiza la conexión directa a MySQL en AWS RDS
 * tanto en ejecución standalone/JUnit como desplegado en Payara 6/7
 * (evitando que el JPADeployer de Payara sustituya la URL por el DefaultDataSource H2).
 */
public class AwsRdsConnectionProvider extends DriverManagerConnectionProviderImpl {

    @Override
    public void configure(Map<String, Object> configurationValues) {
        Map<String, Object> effective = new HashMap<>(configurationValues);

        String driver = firstNonBlank(
                getEnvOrProp("EUREKA_DB_DRIVER"),
                asString(effective.get("jakarta.persistence.jdbc.driver")),
                asString(effective.get("hibernate.connection.driver_class")),
                asString(effective.get("eurekabank.jdbc.driver")),
                "com.mysql.cj.jdbc.Driver"
        );
        String url = firstNonBlank(
                getEnvOrProp("EUREKA_DB_URL"),
                asString(effective.get("jakarta.persistence.jdbc.url")),
                asString(effective.get("hibernate.connection.url")),
                asString(effective.get("eurekabank.jdbc.url"))
        );
        String user = firstNonBlank(
                getEnvOrProp("EUREKA_DB_USER"),
                asString(effective.get("jakarta.persistence.jdbc.user")),
                asString(effective.get("hibernate.connection.username")),
                asString(effective.get("eurekabank.jdbc.user"))
        );
        String password = firstNonBlank(
                getEnvOrProp("EUREKA_DB_PASSWORD"),
                asString(effective.get("jakarta.persistence.jdbc.password")),
                asString(effective.get("hibernate.connection.password")),
                asString(effective.get("eurekabank.jdbc.password"))
        );

        effective.put("hibernate.connection.driver_class", driver);
        effective.put("jakarta.persistence.jdbc.driver", driver);
        if (url != null) {
            effective.put("hibernate.connection.url", url);
            effective.put("jakarta.persistence.jdbc.url", url);
        }
        if (user != null) {
            effective.put("hibernate.connection.username", user);
            effective.put("jakarta.persistence.jdbc.user", user);
        }
        if (password != null) {
            effective.put("hibernate.connection.password", password);
            effective.put("jakarta.persistence.jdbc.password", password);
        }

        super.configure(effective);
    }

    private static String getEnvOrProp(String key) {
        String prop = System.getProperty(key);
        if (prop != null && !prop.isBlank()) {
            return prop;
        }
        String env = System.getenv(key);
        return (env != null && !env.isBlank()) ? env : null;
    }

    private static String asString(Object val) {
        return val != null ? val.toString() : null;
    }

    private static String firstNonBlank(String... values) {
        for (String v : values) {
            if (v != null && !v.isBlank()) {
                return v;
            }
        }
        return null;
    }
}
