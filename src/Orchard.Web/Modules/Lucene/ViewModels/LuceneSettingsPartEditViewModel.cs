using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Lucene.Models;

namespace Lucene.ViewModels
{
    public class LuceneSettingsPartEditViewModel
    {
        public LuceneAnalyzerSelectorMapping[] LuceneAnalyzerSelectorMappings { get; set; }

        public IEnumerable<SelectListItem> LuceneAnalyzerSelectors { get; set; }
    }
}