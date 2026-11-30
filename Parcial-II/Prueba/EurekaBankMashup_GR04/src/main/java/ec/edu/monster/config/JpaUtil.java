package ec.edu.monster.config;

import jakarta.persistence.EntityManager;
import jakarta.persistence.EntityManagerFactory;
import java.util.HashMap;
import java.util.Map;
import org.hibernate.jpa.HibernatePersistenceProvider;

/**
 * Administra el ciclo de vida del EntityManagerFactory de Hibernate/JPA.
 * Permite sobrescribir credenciales mediante variables de entorno o propiedades JVM.
 */
public class JpaUtil {

    private static volatile EntityManagerFactory factory;

    private JpaUtil() {
    }

    private static EntityManagerFactory getFactory() {
        if (factory == null || !factory.isOpen()) {
            synchronized (JpaUtil.class) {
                if (factory == null || !factory.isOpen()) {
                    Map<String, Object> overrides = new HashMap<>();

                    String envUrl = getConfig("EUREKA_DB_URL");
                    String envUser = getConfig("EUREKA_DB_USER");
                    String envPass = getConfig("EUREKA_DB_PASSWORD");

                    if (envUrl != null && !envUrl.isBlank()) {
                        overrides.put("jakarta.persistence.jdbc.url", envUrl);
                        overrides.put("hibernate.connection.url", envUrl);
                    }
                    if (envUser != null && !envUser.isBlank()) {
                        overrides.put("jakarta.persistence.jdbc.user", envUser);
                        overrides.put("hibernate.connection.username", envUser);
                    }
                    if (envPass != null && !envPass.isBlank()) {
                        overrides.put("jakarta.persistence.jdbc.password", envPass);
                        overrides.put("hibernate.connection.password", envPass);
                    }

                    // Invoca directamente HibernatePersistenceProvider para evitar que Payara delegue a EclipseLink
                    factory = new HibernatePersistenceProvider()
                            .createEntityManagerFactory("EurekaBankPU", overrides);
                }
            }
        }
        return factory;
    }

    private static String getConfig(String key) {
        String prop = System.getProperty(key);
        if (prop != null && !prop.isBlank()) {
            return prop;
        }
        return System.getenv(key);
    }

    public static EntityManager getEntityManager() {
        return getFactory().createEntityManager();
    }

    public static void close() {
        synchronized (JpaUtil.class) {
            if (factory != null && factory.isOpen()) {
                factory.close();
            }
            factory = null;
        }
    }
}
