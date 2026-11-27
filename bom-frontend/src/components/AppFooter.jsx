import "../style/AppFooter.css";

const AppFooter = () => {
  const year = new Date().getFullYear();
  return <footer className="footer">{`\u00A9 UNWE User Interface ${year}`}</footer>;
};

export default AppFooter;